using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using SkiaSharp;

namespace Promoria.Services;

/// <summary>An open window that can be captured.</summary>
public sealed record CapturableWindow(IntPtr Handle, string Title, string App)
{
    public override string ToString() => App.Length > 0 ? $"{Title}  —  {App}" : Title;
}

/// <summary>
/// Takes screenshots of other apps' windows (Windows only). The window is drawn by Windows itself,
/// so it does not matter if other windows are on top of it.
/// </summary>
public static class WindowCapture
{
    public static bool IsSupported => OperatingSystem.IsWindows();

    /// <summary>Where captures are saved: Pictures\Promoria, so users can find and reuse them.</summary>
    public static string CaptureFolder { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Promoria");

    public static List<CapturableWindow> ListWindows()
    {
        var windows = new List<CapturableWindow>();
        if (!IsSupported)
            return windows;

        var ownProcess = Environment.ProcessId;
        EnumWindows((handle, _) =>
        {
            if (!IsWindowVisible(handle) || IsCloaked(handle) || GetWindowTextLength(handle) == 0)
                return true;

            // Tool windows (floating palettes, tooltips) are not app windows.
            if ((GetWindowLong(handle, GwlExStyle) & WsExToolWindow) != 0)
                return true;

            GetWindowThreadProcessId(handle, out var processId);
            if (processId == ownProcess)
                return true;

            var title = new StringBuilder(GetWindowTextLength(handle) + 1);
            GetWindowText(handle, title, title.Capacity);
            windows.Add(new CapturableWindow(handle, title.ToString(), ProcessName((int)processId)));
            return true;
        }, IntPtr.Zero);

        return windows;
    }

    /// <summary>The window the user is working in, or null if it is Promoria's own or has no title.</summary>
    public static CapturableWindow? ForegroundWindow()
    {
        if (!IsSupported)
            return null;

        var handle = GetForegroundWindow();
        if (handle == IntPtr.Zero)
            return null;

        GetWindowThreadProcessId(handle, out var processId);
        if (processId == Environment.ProcessId)
            return null;

        var title = new StringBuilder(GetWindowTextLength(handle) + 1);
        GetWindowText(handle, title, title.Capacity);
        return new CapturableWindow(handle, title.ToString(), ProcessName((int)processId));
    }

    /// <summary>Captures the window into a PNG in <see cref="CaptureFolder"/> and returns its path.</summary>
    public static async Task<string> CaptureAsync(CapturableWindow window)
    {
        if (!IsSupported)
            throw new PlatformNotSupportedException();

        // A minimized window has nothing to draw: bring it back and give it a moment to paint.
        if (IsIconic(window.Handle))
        {
            ShowWindow(window.Handle, SwRestore);
            await Task.Delay(400);
        }

        using var bitmap = Capture(window.Handle) ?? throw new InvalidOperationException("Nothing to capture");

        Directory.CreateDirectory(CaptureFolder);
        var path = Path.Combine(CaptureFolder, $"{SafeName(window.App)}-{DateTime.Now:yyyyMMdd-HHmmss}.png");
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        await using var file = File.Create(path);
        data.SaveTo(file);
        return path;
    }

    private static SKBitmap? Capture(IntPtr handle)
    {
        if (!GetWindowRect(handle, out var window))
            return null;

        // The visible frame, without the invisible resize border Windows 10/11 adds around windows.
        if (DwmGetWindowAttribute(handle, DwmwaExtendedFrameBounds, out Rect frame, Marshal.SizeOf<Rect>()) != 0)
            frame = window;

        var width = window.Right - window.Left;
        var height = window.Bottom - window.Top;
        if (width <= 0 || height <= 0)
            return null;

        var screen = GetDC(IntPtr.Zero);
        var memory = CreateCompatibleDC(screen);
        var gdiBitmap = CreateCompatibleBitmap(screen, width, height);
        var old = SelectObject(memory, gdiBitmap);

        try
        {
            if (!PrintWindow(handle, memory, PwRenderFullContent))
                return null;

            var pixels = new byte[width * height * 4];
            var info = new BitmapInfoHeader
            {
                Size = Marshal.SizeOf<BitmapInfoHeader>(),
                Width = width,
                Height = -height, // top-down rows
                Planes = 1,
                BitCount = 32,
            };
            SelectObject(memory, old);
            if (GetDIBits(memory, gdiBitmap, 0, (uint)height, pixels, ref info, 0) == 0)
                return null;

            // GDI leaves the alpha channel empty: the capture is fully opaque.
            for (var i = 3; i < pixels.Length; i += 4)
                pixels[i] = 255;

            using var full = new SKBitmap(new SKImageInfo(width, height, SKColorType.Bgra8888, SKAlphaType.Opaque));
            Marshal.Copy(pixels, 0, full.GetPixels(), pixels.Length);

            var crop = SKRectI.Create(
                Math.Max(0, frame.Left - window.Left), Math.Max(0, frame.Top - window.Top),
                Math.Min(width, frame.Right - frame.Left), Math.Min(height, frame.Bottom - frame.Top));
            using var cropped = new SKBitmap();
            return full.ExtractSubset(cropped, crop) ? cropped.Copy() : full.Copy();
        }
        finally
        {
            SelectObject(memory, old);
            DeleteObject(gdiBitmap);
            DeleteDC(memory);
            ReleaseDC(IntPtr.Zero, screen);
        }
    }

    private static bool IsCloaked(IntPtr handle) =>
        DwmGetWindowAttribute(handle, DwmwaCloaked, out int cloaked, sizeof(int)) == 0 && cloaked != 0;

    private static string ProcessName(int processId)
    {
        try
        {
            using var process = Process.GetProcessById(processId);
            return process.ProcessName;
        }
        catch
        {
            return "";
        }
    }

    /// <summary>
    /// Saves the part of an image given as fractions of its size as a new PNG next to the captures, and returns its
    /// path. The original file is not changed.
    /// </summary>
    public static string Crop(string path, double x, double y, double width, double height)
    {
        using var original = SKBitmap.Decode(path) ?? throw new InvalidOperationException("The image could not be read");
        var area = SKRectI.Create(
            (int)(x * original.Width), (int)(y * original.Height),
            Math.Max(1, (int)(width * original.Width)), Math.Max(1, (int)(height * original.Height)));
        area.Intersect(SKRectI.Create(0, 0, original.Width, original.Height));

        using var part = new SKBitmap();
        if (!original.ExtractSubset(part, area))
            throw new InvalidOperationException("The image could not be cropped");

        Directory.CreateDirectory(CaptureFolder);
        var name = Path.GetFileNameWithoutExtension(path);
        var cropped = Path.Combine(CaptureFolder, $"{name}-crop-{DateTime.Now:yyyyMMdd-HHmmss}.png");
        using var image = SKImage.FromBitmap(part);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        using var file = File.Create(cropped);
        data.SaveTo(file);
        return cropped;
    }

    /// <summary>
    /// Where the window is on the screen, in pixels, without the invisible resize border; null if it has no size.
    /// A minimized window is brought back first.
    /// </summary>
    public static (int X, int Y, int Width, int Height)? Bounds(IntPtr handle)
    {
        if (IsIconic(handle))
            ShowWindow(handle, SwRestore);

        if (DwmGetWindowAttribute(handle, DwmwaExtendedFrameBounds, out Rect frame, Marshal.SizeOf<Rect>()) != 0
            && !GetWindowRect(handle, out frame))
            return null;

        var width = frame.Right - frame.Left;
        var height = frame.Bottom - frame.Top;
        return width > 1 && height > 1 ? (frame.Left, frame.Top, width, height) : null;
    }

    internal static string SafeName(string name)
    {
        var safe = string.Concat(name.Where(c => !Path.GetInvalidFileNameChars().Contains(c)));
        return safe.Length == 0 ? "capture" : safe;
    }

    // ── Win32 ──────────────────────────────────────────────────────────────

    private const int GwlExStyle = -20;
    private const int WsExToolWindow = 0x80;
    private const int SwRestore = 9;
    private const uint PwRenderFullContent = 2;
    private const int DwmwaExtendedFrameBounds = 9;
    private const int DwmwaCloaked = 14;

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect
    {
        public int Left, Top, Right, Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BitmapInfoHeader
    {
        public int Size;
        public int Width;
        public int Height;
        public short Planes;
        public short BitCount;
        public int Compression;
        public int SizeImage;
        public int XPelsPerMeter;
        public int YPelsPerMeter;
        public int ClrUsed;
        public int ClrImportant;
    }

    private delegate bool EnumWindowsProc(IntPtr handle, IntPtr parameter);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr parameter);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindowVisible(IntPtr handle);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsIconic(IntPtr handle);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ShowWindow(IntPtr handle, int command);

    [DllImport("user32.dll", EntryPoint = "GetWindowTextLengthW")]
    private static extern int GetWindowTextLength(IntPtr handle);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetWindowTextW")]
    private static extern int GetWindowText(IntPtr handle, StringBuilder text, int maxCount);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static extern int GetWindowLong(IntPtr handle, int index);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr handle, out uint processId);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetWindowRect(IntPtr handle, out Rect rect);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PrintWindow(IntPtr handle, IntPtr hdc, uint flags);

    [DllImport("user32.dll")]
    private static extern IntPtr GetDC(IntPtr handle);

    [DllImport("user32.dll")]
    private static extern int ReleaseDC(IntPtr handle, IntPtr hdc);

    [DllImport("dwmapi.dll")]
    private static extern int DwmGetWindowAttribute(IntPtr handle, int attribute, out Rect value, int size);

    [DllImport("dwmapi.dll")]
    private static extern int DwmGetWindowAttribute(IntPtr handle, int attribute, out int value, int size);

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateCompatibleDC(IntPtr hdc);

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateCompatibleBitmap(IntPtr hdc, int width, int height);

    [DllImport("gdi32.dll")]
    private static extern IntPtr SelectObject(IntPtr hdc, IntPtr gdiObject);

    [DllImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeleteObject(IntPtr gdiObject);

    [DllImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeleteDC(IntPtr hdc);

    [DllImport("gdi32.dll")]
    private static extern int GetDIBits(IntPtr hdc, IntPtr bitmap, uint start, uint lines, byte[] bits, ref BitmapInfoHeader info, uint usage);
}
