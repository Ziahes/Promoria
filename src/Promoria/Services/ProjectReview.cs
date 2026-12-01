using System.Globalization;
using Promoria.Localization;
using Promoria.Models;
using SkiaSharp;

namespace Promoria.Services;

/// <summary>
/// Looks over a project before it is exported for what usually goes wrong: scenes without text or with too much
/// to read, screenshots that will look blurry, a video too long to be a Short, and a missing logo, name or link.
/// </summary>
public static class ProjectReview
{
    // A short caption is read at about three words a second.
    private const double WordsPerSecond = 3.5;

    // Beyond this the picture is stretched enough to look soft.
    private const double MaxUpscale = 1.8;

    // Vertical and square videos up to three minutes count as YouTube Shorts.
    private const double ShortsSeconds = 180;

    public static List<string> Check(PromoProject project, UiText text)
    {
        var issues = new List<string>();
        var scenes = project.Scenes;
        var format = VideoFormat.FromId(project.Format);

        var noText = scenes
            .Select((scene, index) => (scene, index))
            .Where(s => !s.scene.IsOutro && string.IsNullOrWhiteSpace(s.scene.Text))
            .Select(s => (s.index + 1).ToString(CultureInfo.InvariantCulture))
            .ToList();
        if (noText.Count > 0)
            issues.Add(string.Format(text.ReviewNoTextFormat, string.Join(", ", noText)));

        for (var i = 0; i < scenes.Count; i++)
        {
            var scene = scenes[i];
            var words = scene.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
            if (words > 0 && words / (double)scene.Duration > WordsPerSecond)
                issues.Add(string.Format(text.ReviewTooMuchTextFormat, i + 1, scene.Duration.ToString("0.#")));

            if (Upscale(scene, format, project.DeviceFrame) > MaxUpscale)
                issues.Add(string.Format(text.ReviewBlurryFormat, i + 1));
        }

        var formats = new[] { project.Format }.Concat(project.ExtraFormats).Select(VideoFormat.FromId);
        var seconds = VideoContent.From(project).TotalSeconds;
        if (seconds > ShortsSeconds && formats.Any(f => f.Height >= f.Width))
            issues.Add(string.Format(text.ReviewTooLongFormat, Math.Round(seconds)));

        if (string.IsNullOrWhiteSpace(project.AppName))
            issues.Add(text.ReviewNoName);
        if (string.IsNullOrEmpty(project.LogoPath))
            issues.Add(text.ReviewNoLogo);
        if (scenes.Any(s => s.IsOutro) && string.IsNullOrWhiteSpace(project.Link))
            issues.Add(text.ReviewNoLink);

        return issues;
    }

    /// <summary>
    /// How much the screenshot is stretched in the video at its closest zoom, using the same space the frame
    /// drawer gives it (with two lines of text above). 1 means one pixel of the capture per pixel of the video.
    /// </summary>
    private static double Upscale(Scene scene, VideoFormat f, bool deviceFrame)
    {
        if (scene.ImagePath is not { } path || scene.IsOutro || Size(path) is not { Width: > 0 } size)
            return 0;

        var (width, height) = size;

        var boxWidth = f.Width - 2 * f.ImageMargin;
        var top = f.TextTop + 2 * f.TextSize * 1.18 + f.TextGap;
        var boxHeight = f.Height - f.BottomMargin - top;
        var fit = Math.Min(boxWidth / width, boxHeight / height) * (deviceFrame ? 0.82 : 1);

        var zoom = 1.0;
        foreach (var area in scene.FocusAreas)
        {
            var fill = Math.Min(boxWidth / (area.Width * width * fit), boxHeight / (area.Height * height * fit));
            zoom = Math.Max(zoom, Math.Clamp(fill, 1, 3));
        }

        return fit * zoom;
    }

    private static (double Width, double Height)? Size(string path)
    {
        if (!File.Exists(path))
            return null;

        if (VideoClips.IsVideo(path))
            return VideoClips.Probe(path) is { } clip ? ((double)clip.Width, (double)clip.Height) : null;

        try
        {
            // Only the header is read, not the whole picture.
            using var codec = SKCodec.Create(path);
            return codec is null ? null : ((double)codec.Info.Width, (double)codec.Info.Height);
        }
        catch
        {
            return null;
        }
    }
}
