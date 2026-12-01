using System.Diagnostics;

namespace Promoria.Services;

/// <summary>An H.264 encoder FFmpeg can use, with the settings that give Promoria's quality.</summary>
public sealed record VideoEncoder(string Name, IReadOnlyList<string> Arguments);

/// <summary>
/// The processor's encoder, and the graphics card's when the PC has one that works: NVIDIA (NVENC),
/// AMD (AMF) or Intel (Quick Sync). The card's encoder is usually several times faster.
/// </summary>
public static class VideoEncoders
{
    public static VideoEncoder Processor { get; } =
        new("x264", ["-c:v", "libx264", "-preset", "veryfast", "-crf", "20", "-pix_fmt", "yuv420p"]);

    private static readonly VideoEncoder[] GraphicsCards =
    [
        new("NVIDIA (NVENC)", ["-c:v", "h264_nvenc", "-preset", "p5", "-rc", "vbr", "-cq", "21", "-b:v", "0", "-pix_fmt", "yuv420p"]),
        new("AMD (AMF)", ["-c:v", "h264_amf", "-quality", "quality", "-rc", "cqp", "-qp_i", "20", "-qp_p", "22", "-pix_fmt", "yuv420p"]),
        new("Intel (Quick Sync)", ["-c:v", "h264_qsv", "-preset", "medium", "-global_quality", "22", "-pix_fmt", "nv12"]),
    ];

    private static Task<VideoEncoder?>? _detection;

    /// <summary>
    /// The graphics card's encoder, or null if none works on this PC. Each one is tried on a tiny test video,
    /// because FFmpeg can list an encoder whose card or driver is missing. Checked once per run.
    /// </summary>
    public static Task<VideoEncoder?> DetectAsync() => _detection ??= Task.Run(Detect);

    private static VideoEncoder? Detect()
    {
        foreach (var encoder in GraphicsCards)
        {
            try
            {
                var start = new ProcessStartInfo(VideoExporter.FindFfmpeg())
                {
                    UseShellExecute = false,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                };
                foreach (var argument in new[] { "-hide_banner", "-v", "error", "-nostdin", "-f", "lavfi", "-i", "color=black:s=640x360:r=30:d=0.3" })
                    start.ArgumentList.Add(argument);
                foreach (var argument in encoder.Arguments)
                    start.ArgumentList.Add(argument);
                foreach (var argument in new[] { "-f", "null", "-" })
                    start.ArgumentList.Add(argument);

                using var process = Process.Start(start);
                if (process is null)
                    continue;
                process.StandardError.ReadToEndAsync();
                if (!process.WaitForExit(15000))
                {
                    process.Kill(entireProcessTree: true);
                    continue;
                }

                if (process.ExitCode == 0)
                    return encoder;
            }
            catch
            {
                // FFmpeg missing or the encoder unusable: try the next one.
            }
        }

        return null;
    }
}
