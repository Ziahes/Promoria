using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Promoria.Localization;

namespace Promoria.Views;

/// <summary>
/// Small card in the corner while capture mode is on. It never takes the focus from the app being captured.
/// </summary>
public partial class CaptureNoticeWindow : Window
{
    private readonly UiText? _text;

    public event Action? StopRequested;

    public CaptureNoticeWindow() => InitializeComponent();

    public CaptureNoticeWindow(UiText text) : this()
    {
        _text = text;
        TitleText.Text = text.CaptureModeTitle;
        DetailText.Text = text.CaptureModeHint;
        StopButton.Content = text.StopCapture;
        Opened += (_, _) =>
        {
            MoveToCorner();
            HideFromRecordings();
        };
    }

    public void ShowCaptured(int count)
    {
        if (_text is not null)
            DetailText.Text = string.Format(_text.CapturedFormat, count);
    }

    public void ShowRecording()
    {
        if (_text is not null)
            DetailText.Text = _text.RecordingClip;
    }

    public void ShowFailed()
    {
        if (_text is not null)
            DetailText.Text = _text.CaptureFailed;
    }

    private void MoveToCorner()
    {
        var screen = Screens.Primary ?? Screens.All.FirstOrDefault();
        if (screen is null)
            return;

        var area = screen.WorkingArea;
        var margin = (int)(16 * screen.Scaling);
        Position = new PixelPoint(
            area.Right - (int)(Bounds.Width * screen.Scaling) - margin,
            area.Bottom - (int)(Bounds.Height * screen.Scaling) - margin);
    }

    /// <summary>
    /// Keeps this card out of screenshots and clips (Windows 10 2004 and later), so it never shows up in the
    /// video even when it sits over the window being recorded.
    /// </summary>
    private void HideFromRecordings()
    {
        const uint excludeFromCapture = 0x11;
        if (OperatingSystem.IsWindows() && TryGetPlatformHandle() is { } handle)
            SetWindowDisplayAffinity(handle.Handle, excludeFromCapture);
    }

    private void OnStop(object? sender, RoutedEventArgs e) => StopRequested?.Invoke();

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowDisplayAffinity(IntPtr handle, uint affinity);
}
