using System.ComponentModel;
using System.Diagnostics;
using SkiaSharp;

namespace Promoria.Services;

public sealed class FfmpegMissingException() : Exception("FFmpeg not found");

/// <summary>
/// Draws every frame with <see cref="FrameDrawer"/> and pipes them to FFmpeg, which writes the MP4.
/// </summary>
public static class VideoExporter
{
    public const int DefaultFps = 30;


    public static async Task ExportAsync(
        VideoContent video,
        string? musicPath,
        string? voicePath,
        string outputPath,
        IProgress<double> progress,
        CancellationToken cancellationToken,
        double musicVolume = 1,
        double voiceVolume = 1,
        int fps = DefaultFps,
        VideoEncoder? encoder = null)
    {
        var scenes = video.Scenes;
        var frameCounts = scenes.Select(s => Math.Max(1, (int)Math.Round(s.Duration * fps))).ToArray();
        var totalFrames = frameCounts.Sum();

        using var process = StartFfmpeg(video.Format, musicPath, voicePath, outputPath, musicVolume, voiceVolume, fps, encoder ?? VideoEncoders.Processor);
        var errors = new Queue<string>();
        process.ErrorDataReceived += (_, e) =>
        {
            if (string.IsNullOrWhiteSpace(e.Data))
                return;
            lock (errors)
            {
                errors.Enqueue(e.Data);
                if (errors.Count > 5)
                    errors.Dequeue();
            }
        };
        process.BeginErrorReadLine();

        try
        {
            await Task.Run(() =>
            {
                using var cache = new BitmapCache();
                var drawer = new FrameDrawer(cache);
                using var bitmap = new SKBitmap(new SKImageInfo(video.Format.Width, video.Format.Height, SKColorType.Bgra8888, SKAlphaType.Premul));
                using var canvas = new SKCanvas(bitmap);
                var input = process.StandardInput.BaseStream;
                var written = 0;

                for (var i = 0; i < scenes.Count; i++)
                {
                    for (var frame = 0; frame < frameCounts[i]; frame++)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        drawer.Draw(canvas, video, i, frame / (double)fps);
                        canvas.Flush();
                        input.Write(bitmap.GetPixelSpan());
                        progress.Report(++written * 100.0 / totalFrames);
                    }
                }

                input.Close();
            }, cancellationToken);

            await process.WaitForExitAsync(cancellationToken);
            if (process.ExitCode != 0)
                throw new InvalidOperationException(LastErrors(errors));
        }
        catch (IOException)
        {
            // FFmpeg closed the pipe early: its own message says why.
            Kill(process);
            DeleteQuietly(outputPath);
            await Task.Delay(200, CancellationToken.None);
            throw new InvalidOperationException(LastErrors(errors));
        }
        catch
        {
            Kill(process);
            DeleteQuietly(outputPath);
            throw;
        }
    }

    private static Process StartFfmpeg(VideoFormat format, string? musicPath, string? voicePath, string outputPath,
        double musicVolume, double voiceVolume, int fps, VideoEncoder encoder)
    {
        var start = new ProcessStartInfo(FindFfmpeg())
        {
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
        };

        var args = start.ArgumentList;
        foreach (var arg in new[] { "-hide_banner", "-loglevel", "error", "-y",
                     "-f", "rawvideo", "-pix_fmt", "bgra", "-s", $"{format.Width}x{format.Height}", "-r", $"{fps}", "-i", "-" })
            args.Add(arg);

        var hasMusic = !string.IsNullOrEmpty(musicPath) && File.Exists(musicPath);
        var hasVoice = !string.IsNullOrEmpty(voicePath) && File.Exists(voicePath);
        // The music track is made to the video's length and already lowered under the voice. Both tracks are
        // padded with silence so the audio never ends before the picture.
        string? audioGraph = null;
        if (hasMusic)
        {
            args.Add("-i");
            args.Add(musicPath!);
        }

        if (hasVoice)
        {
            args.Add("-i");
            args.Add(voicePath!);
        }

        // The user's volumes, and a limiter so loud settings do not clip.
        var music = FormattableString.Invariant($"volume={musicVolume:0.###}");
        var voice = FormattableString.Invariant($"volume={voiceVolume:0.###}");
        const string musicEnd = "apad";
        const string limiter = "alimiter=limit=0.95:level=0";
        if (hasMusic && hasVoice)
            audioGraph = $"[1:a]{music},{musicEnd}[m];[2:a]{voice},apad[v];[m][v]amix=inputs=2:duration=first:normalize=0,{limiter}[a]";
        else if (hasMusic)
            audioGraph = $"[1:a]{music},{musicEnd},{limiter}[a]";
        else if (hasVoice)
            audioGraph = $"[1:a]{voice},apad,{limiter}[a]";

        if (audioGraph is not null)
        {
            foreach (var arg in new[] { "-filter_complex", audioGraph, "-map", "0:v", "-map", "[a]",
                         "-c:a", "aac", "-b:a", "192k", "-shortest" })
                args.Add(arg);
        }

        foreach (var arg in encoder.Arguments.Concat(["-movflags", "+faststart", outputPath]))
            args.Add(arg);

        try
        {
            return Process.Start(start) ?? throw new FfmpegMissingException();
        }
        catch (Win32Exception)
        {
            throw new FfmpegMissingException();
        }
    }

    /// <summary>The ffmpeg.exe next to Promoria (the installer ships one), or the one on PATH.</summary>
    internal static string FindFfmpeg()
    {
        var local = Path.Combine(AppContext.BaseDirectory, "ffmpeg.exe");
        return File.Exists(local) ? local : "ffmpeg";
    }

    private static string LastErrors(Queue<string> errors)
    {
        lock (errors)
            return errors.Count > 0 ? string.Join(" ", errors) : "FFmpeg stopped unexpectedly.";
    }

    private static void Kill(Process process)
    {
        try
        {
            if (process.HasExited)
                return;

            process.Kill(entireProcessTree: true);
            // Wait so the partial video is no longer in use when it is deleted.
            process.WaitForExit(3000);
        }
        catch
        {
            // Already gone.
        }
    }

    private static void DeleteQuietly(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch
        {
            // A leftover partial file is not worth an error on top of the real one.
        }
    }
}
