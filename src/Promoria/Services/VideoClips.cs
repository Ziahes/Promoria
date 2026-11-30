using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using SkiaSharp;

namespace Promoria.Services;

/// <summary>Length and size of a video clip.</summary>
public sealed record ClipInfo(double Seconds, int Width, int Height);

/// <summary>
/// Video clips as scenes: recognising them, measuring them and making a still of their first moments for
/// thumbnails and the focus editor. All the work is done by FFmpeg.
/// </summary>
public static partial class VideoClips
{
    public static readonly string[] Extensions = [".mp4", ".mov", ".mkv", ".webm", ".avi", ".m4v"];

    /// <summary>Longest clip that can be recorded, in seconds.</summary>
    public const int MaxRecordSeconds = 60;

    private static readonly Dictionary<string, ClipInfo?> Infos = new(StringComparer.OrdinalIgnoreCase);

    private static readonly string PosterFolder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Promoria", "posters");

    public static bool IsVideo(string? path) =>
        !string.IsNullOrEmpty(path) && Extensions.Contains(Path.GetExtension(path).ToLowerInvariant());

    /// <summary>Length and size of a clip, or null if FFmpeg cannot read it.</summary>
    public static ClipInfo? Probe(string path)
    {
        lock (Infos)
        {
            if (Infos.TryGetValue(path, out var known))
                return known;
        }

        ClipInfo? info = null;
        try
        {
            // FFmpeg prints what it knows about the input and stops, because no output is given.
            var output = Run(["-hide_banner", "-i", path], TimeSpan.FromSeconds(10));
            var duration = DurationPattern().Match(output);
            var size = SizePattern().Match(output);
            if (duration.Success && size.Success)
            {
                var seconds = TimeSpan.Parse(duration.Groups[1].Value, CultureInfo.InvariantCulture).TotalSeconds;
                info = new ClipInfo(seconds, int.Parse(size.Groups[1].Value), int.Parse(size.Groups[2].Value));
            }
        }
        catch
        {
            // Not readable: the scene simply shows nothing.
        }

        lock (Infos)
            Infos[path] = info;
        return info;
    }

    /// <summary>A still from the start of the clip, saved once per clip version; null if it cannot be made.</summary>
    public static string? Poster(string path)
    {
        if (!File.Exists(path))
            return null;

        var key = Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes($"{path}|{File.GetLastWriteTimeUtc(path).Ticks}")));
        var poster = Path.Combine(PosterFolder, $"{key[..16]}.png");
        if (File.Exists(poster))
            return poster;

        try
        {
            Directory.CreateDirectory(PosterFolder);
            var at = Math.Min(0.5, (Probe(path)?.Seconds ?? 1) / 2).ToString("0.###", CultureInfo.InvariantCulture);
            Run(["-hide_banner", "-v", "error", "-ss", at, "-i", path, "-frames:v", "1", "-vf", "scale='min(1920,iw)':-2", "-y", poster],
                TimeSpan.FromSeconds(15));
            return File.Exists(poster) ? poster : null;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>A scene length that fits the clip: its own length, rounded to half seconds, within the editor's limits.</summary>
    public static decimal SceneSeconds(string path)
    {
        var seconds = Probe(path)?.Seconds ?? 4;
        return Math.Clamp(Math.Ceiling((decimal)seconds * 2) / 2, 1, 30);
    }

    private static string Run(IEnumerable<string> arguments, TimeSpan timeout)
    {
        var start = new ProcessStartInfo(VideoExporter.FindFfmpeg())
        {
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var argument in arguments)
            start.ArgumentList.Add(argument);

        using var process = Process.Start(start)!;
        var errors = process.StandardError.ReadToEndAsync();
        process.StandardOutput.ReadToEndAsync();
        if (!process.WaitForExit(timeout))
            process.Kill(entireProcessTree: true);
        return errors.Result;
    }

    [GeneratedRegex(@"Duration: (\d+:\d+:\d+(?:\.\d+)?)")]
    private static partial Regex DurationPattern();

    [GeneratedRegex(@"Video: .*?, (\d{2,5})x(\d{2,5})")]
    private static partial Regex SizePattern();
}

/// <summary>
/// Records a window to an MP4 file with FFmpeg's screen grabber, without sound, until <see cref="StopAsync"/>
/// or <see cref="VideoClips.MaxRecordSeconds"/>. The area recorded is where the window is when recording starts.
/// </summary>
public sealed class ClipRecorder
{
    private readonly Process _process;

    public string Path { get; }

    /// <summary>Finishes when FFmpeg has written the file, whether stopped or at the time limit.</summary>
    public Task Completed { get; }

    private ClipRecorder(Process process, string path)
    {
        _process = process;
        Path = path;
        Completed = process.WaitForExitAsync();
    }

    public static ClipRecorder Start(CapturableWindow window)
    {
        var (x, y, width, height) = WindowCapture.Bounds(window.Handle)
            ?? throw new InvalidOperationException("The window has no size");

        Directory.CreateDirectory(WindowCapture.CaptureFolder);
        var path = System.IO.Path.Combine(WindowCapture.CaptureFolder, $"{WindowCapture.SafeName(window.App)}-{DateTime.Now:yyyyMMdd-HHmmss}.mp4");

        // H.264 needs even sizes.
        var start = new ProcessStartInfo(VideoExporter.FindFfmpeg())
        {
            RedirectStandardInput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var argument in new[]
                 {
                     "-hide_banner", "-v", "error", "-f", "gdigrab", "-framerate", "30", "-draw_mouse", "1",
                     "-offset_x", $"{x}", "-offset_y", $"{y}", "-video_size", $"{width & ~1}x{height & ~1}", "-i", "desktop",
                     "-t", $"{VideoClips.MaxRecordSeconds}",
                     "-c:v", "libx264", "-preset", "ultrafast", "-crf", "18", "-pix_fmt", "yuv420p", "-y", path,
                 })
        {
            start.ArgumentList.Add(argument);
        }

        var process = Process.Start(start) ?? throw new InvalidOperationException("FFmpeg did not start");
        process.StandardError.ReadToEndAsync();
        return new ClipRecorder(process, path);
    }

    /// <summary>Asks FFmpeg to finish the file (as pressing Q would) and waits for it.</summary>
    public async Task<string> StopAsync()
    {
        try
        {
            if (!_process.HasExited)
            {
                await _process.StandardInput.WriteAsync('q');
                await _process.StandardInput.FlushAsync();
            }
        }
        catch (IOException)
        {
            // Already finishing.
        }

        if (await Task.WhenAny(Completed, Task.Delay(5000)) != Completed)
            _process.Kill(entireProcessTree: true);

        _process.Dispose();
        return Path;
    }
}

/// <summary>
/// Gives the frames of a clip one by one, at 30 per second of clip time. FFmpeg decodes ahead in order, which is
/// how both the export and the preview play; jumping back or far ahead starts it again at the new place.
/// Past the end the last frame stays.
/// </summary>
public sealed class ClipReader : IDisposable
{
    private const int Fps = 30;

    private readonly string _path;
    private readonly int _frameCount;
    private readonly byte[] _buffer;
    private readonly SKBitmap _frame;
    private Process? _process;
    private Stream? _output;
    private int _next;
    private int _current = -1;
    private bool _ended;

    private ClipReader(string path, ClipInfo info, int maxWidth)
    {
        _path = path;
        _frameCount = Math.Max(1, (int)(info.Seconds * Fps));
        var scale = Math.Min(1, maxWidth / (double)info.Width);
        Width = Math.Max(2, (int)(info.Width * scale) & ~1);
        Height = Math.Max(2, (int)(info.Height * scale) & ~1);
        _buffer = new byte[Width * Height * 4];
        _frame = new SKBitmap(new SKImageInfo(Width, Height, SKColorType.Bgra8888, SKAlphaType.Premul));
    }

    public int Width { get; }

    public int Height { get; }

    public static ClipReader? Open(string path, int maxWidth) =>
        VideoClips.Probe(path) is { Width: > 0, Height: > 0 } info ? new ClipReader(path, info, maxWidth) : null;

    public SKBitmap? Frame(double seconds)
    {
        var index = Math.Clamp((int)(seconds * Fps), 0, _frameCount - 1);
        if (index == _current)
            return _frame;

        if (_process is null || index < _next || index - _next > 90)
            Restart(index);

        while (_next <= index && !_ended)
            ReadFrame();

        return _current >= 0 ? _frame : null;
    }

    private void Restart(int index)
    {
        Close();
        var start = new ProcessStartInfo(VideoExporter.FindFfmpeg())
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var argument in new[]
                 {
                     "-hide_banner", "-v", "error", "-nostdin",
                     "-ss", (index / (double)Fps).ToString("0.###", CultureInfo.InvariantCulture), "-i", _path,
                     "-vf", $"fps={Fps},scale={Width}:{Height}", "-f", "rawvideo", "-pix_fmt", "bgra", "-",
                 })
        {
            start.ArgumentList.Add(argument);
        }

        _process = Process.Start(start);
        _process?.StandardError.ReadToEndAsync();
        _output = _process?.StandardOutput.BaseStream;
        _next = index;
        _ended = _process is null;
    }

    private void ReadFrame()
    {
        try
        {
            _output!.ReadExactly(_buffer);
        }
        catch (IOException)
        {
            // End of the clip, or FFmpeg stopped.
            _ended = true;
            return;
        }

        Marshal.Copy(_buffer, 0, _frame.GetPixels(), _buffer.Length);
        _frame.NotifyPixelsChanged();
        _current = _next++;
    }

    private void Close()
    {
        try
        {
            if (_process is { HasExited: false })
                _process.Kill(entireProcessTree: true);
        }
        catch
        {
            // Already gone.
        }

        _process?.Dispose();
        _process = null;
        _output = null;
    }

    public void Dispose()
    {
        Close();
        _frame.Dispose();
    }
}
