using Promoria.Models;
using SkiaSharp;

namespace Promoria.Services;

/// <summary>What one scene shows, copied from the project so drawing never touches the live UI objects.</summary>
public sealed record SceneContent(string? ImagePath, string Text, double Duration, FocusArea? Focus);

/// <summary>Everything one video shows.</summary>
public sealed record VideoContent(string AppName, string AccentColor, string? LogoPath, IReadOnlyList<SceneContent> Scenes)
{
    public double TotalSeconds => Scenes.Sum(s => s.Duration);

    public static VideoContent From(PromoProject project) => new(
        project.AppName.Trim(),
        project.AccentColor,
        project.LogoPath,
        project.Scenes.Select(s => new SceneContent(s.ImagePath, s.Text, (double)Math.Max(0.5m, s.Duration), s.Focus)).ToList());
}

/// <summary>Decoded images, kept so the same screenshot is not decoded again for every frame.</summary>
public sealed class BitmapCache : IDisposable
{
    private readonly Dictionary<string, SKBitmap?> _bitmaps = new(StringComparer.OrdinalIgnoreCase);

    public SKBitmap? Get(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return null;

        if (!_bitmaps.TryGetValue(path, out var bitmap))
        {
            try
            {
                bitmap = File.Exists(path) ? SKBitmap.Decode(path) : null;
            }
            catch
            {
                bitmap = null;
            }

            _bitmaps[path] = bitmap;
        }

        return bitmap;
    }

    public void Dispose()
    {
        foreach (var bitmap in _bitmaps.Values)
            bitmap?.Dispose();
        _bitmaps.Clear();
    }
}

/// <summary>
/// Draws the frames of the video: background in the app's color, logo and name at the top,
/// the caption, and the screenshot, which zooms into the scene's focus area.
/// </summary>
public sealed class FrameDrawer(BitmapCache cache)
{
    public const int Width = 1080;
    public const int Height = 1920;

    private const float SideMargin = 70;
    private const float ImageMargin = 40;
    private const float HeaderY = 150;
    private const float LogoSize = 88;
    private const float TextTop = 300;
    private const float BottomMargin = 110;
    private const float SceneFade = 0.2f;

    private static readonly SKTypeface Bold =
        SKTypeface.FromFamilyName("Segoe UI", SKFontStyleWeight.Bold, SKFontStyleWidth.Normal, SKFontStyleSlant.Upright)
        ?? SKTypeface.Default;

    /// <summary>Draws one frame. <paramref name="sceneIndex"/> can be -1 to draw only the background.</summary>
    public void Draw(SKCanvas canvas, VideoContent video, int sceneIndex, double time)
    {
        var accent = SKColor.TryParse(video.AccentColor, out var parsed) ? parsed : new SKColor(0x8B, 0x5C, 0xF6);

        DrawBackground(canvas, accent);
        DrawHeader(canvas, video.AppName, cache.Get(video.LogoPath));

        if (sceneIndex < 0 || sceneIndex >= video.Scenes.Count)
            return;

        var scene = video.Scenes[sceneIndex];
        var t = (float)time;
        var duration = (float)scene.Duration;
        var image = cache.Get(scene.ImagePath);
        var textBottom = TextTop;

        if (!string.IsNullOrWhiteSpace(scene.Text))
        {
            var size = image is null ? 104f : 80f;
            var lines = Wrap(scene.Text, size, Width - SideMargin * 2);
            var lineHeight = size * 1.18f;
            var top = image is null ? (Height - lines.Count * lineHeight) / 2 : TextTop;

            var p = EaseOut(Progress(t, 0.1f, 0.5f));
            DrawLines(canvas, lines, size, lineHeight, top + (1 - p) * 40, (byte)(255 * p));
            textBottom = top + lines.Count * lineHeight;
        }

        if (image is not null)
        {
            var top = textBottom + 60;
            var box = new SKRect(ImageMargin, top, Width - ImageMargin, Height - BottomMargin);
            DrawScreenshot(canvas, image, box, scene.Focus, t, duration);
        }

        // Short fade from and to black between scenes.
        var fade = Math.Max(1 - t / SceneFade, 1 - (duration - t) / SceneFade);
        if (fade > 0)
        {
            using var black = new SKPaint { Color = SKColors.Black.WithAlpha((byte)(255 * Math.Min(1, fade))) };
            canvas.DrawRect(0, 0, Width, Height, black);
        }
    }

    private static void DrawBackground(SKCanvas canvas, SKColor accent)
    {
        var top = Mix(accent, SKColors.Black, 0.55f);
        var bottom = new SKColor(10, 9, 14);

        using var gradient = new SKPaint
        {
            Shader = SKShader.CreateLinearGradient(new SKPoint(0, 0), new SKPoint(0, Height), [top, bottom], SKShaderTileMode.Clamp),
        };
        canvas.DrawRect(0, 0, Width, Height, gradient);

        using var glow = new SKPaint
        {
            Shader = SKShader.CreateRadialGradient(new SKPoint(Width / 2f, 0), Width * 0.9f,
                [accent.WithAlpha(110), accent.WithAlpha(0)], SKShaderTileMode.Clamp),
        };
        canvas.DrawRect(0, 0, Width, Height, glow);
    }

    private static void DrawHeader(SKCanvas canvas, string appName, SKBitmap? logo)
    {
        if (logo is null && appName.Length == 0)
            return;

        using var paint = TextPaint(54, 255);
        var nameWidth = appName.Length > 0 ? paint.MeasureText(appName) : 0;
        var gap = logo is not null && nameWidth > 0 ? 24 : 0;
        var x = (Width - ((logo is null ? 0 : LogoSize) + gap + nameWidth)) / 2;

        if (logo is not null)
        {
            var rect = SKRect.Create(x, HeaderY - LogoSize / 2, LogoSize, LogoSize);
            DrawRounded(canvas, logo, new SKRect(0, 0, logo.Width, logo.Height), rect, 20, 255);
            x += LogoSize + gap;
        }

        if (nameWidth > 0)
            canvas.DrawText(appName, x, HeaderY + 54 * 0.35f, paint);
    }

    private static void DrawLines(SKCanvas canvas, List<string> lines, float size, float lineHeight, float top, byte alpha)
    {
        using var paint = TextPaint(size, alpha);
        for (var i = 0; i < lines.Count; i++)
        {
            var width = paint.MeasureText(lines[i]);
            canvas.DrawText(lines[i], (Width - width) / 2, top + i * lineHeight + size * 0.9f, paint);
        }
    }

    /// <summary>
    /// Shows the whole screenshot first, then moves the camera to the focus area, which grows to fill the space.
    /// Without a focus area the camera drifts slowly into the center.
    /// </summary>
    private static void DrawScreenshot(SKCanvas canvas, SKBitmap image, SKRect box, FocusArea? focus, float t, float duration)
    {
        var full = new SKRect(0, 0, image.Width, image.Height);
        SKRect source;

        if (focus is not null)
        {
            var target = SKRect.Create(
                (float)(focus.X * image.Width), (float)(focus.Y * image.Height),
                (float)(focus.Width * image.Width), (float)(focus.Height * image.Height));
            var zoomStart = Math.Min(0.7f, duration * 0.25f);
            var zoomLength = Math.Min(1.1f, duration * 0.4f);
            source = Lerp(full, target, EaseInOut(Progress(t, zoomStart, zoomLength)));
        }
        else
        {
            var drift = 0.06f * Math.Clamp(t / duration, 0, 1);
            source = SKRect.Inflate(full, -full.Width * drift / 2, -full.Height * drift / 2);
        }

        var p = EaseOut(Progress(t, 0.25f, 0.6f));
        var dest = Fit(source, box);
        dest.Offset(0, (1 - p) * 60);

        using (var shadow = new SKPaint
        {
            Color = SKColors.Black.WithAlpha((byte)(200 * p)),
            ImageFilter = SKImageFilter.CreateBlur(36, 36),
        })
        {
            canvas.DrawRoundRect(new SKRoundRect(SKRect.Create(dest.Left, dest.Top + 24, dest.Width, dest.Height), 28), shadow);
        }

        DrawRounded(canvas, image, source, dest, 28, (byte)(255 * p));
    }

    private static void DrawRounded(SKCanvas canvas, SKBitmap bitmap, SKRect source, SKRect dest, float radius, byte alpha)
    {
        using var paint = new SKPaint { IsAntialias = true, FilterQuality = SKFilterQuality.High, Color = SKColors.White.WithAlpha(alpha) };
        canvas.Save();
        canvas.ClipRoundRect(new SKRoundRect(dest, radius), SKClipOperation.Intersect, true);
        canvas.DrawBitmap(bitmap, source, dest, paint);
        canvas.Restore();
    }

    private static SKPaint TextPaint(float size, byte alpha) => new()
    {
        Typeface = Bold,
        TextSize = size,
        IsAntialias = true,
        Color = SKColors.White.WithAlpha(alpha),
    };

    /// <summary>Splits the text into lines that fit the width. Line breaks typed by the user are kept.</summary>
    private static List<string> Wrap(string text, float size, float maxWidth)
    {
        using var paint = TextPaint(size, 255);
        var lines = new List<string>();

        foreach (var paragraph in text.Replace("\r", "").Split('\n'))
        {
            var line = "";
            foreach (var word in paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                var candidate = line.Length == 0 ? word : line + " " + word;
                if (line.Length > 0 && paint.MeasureText(candidate) > maxWidth)
                {
                    lines.Add(line);
                    line = word;
                }
                else
                {
                    line = candidate;
                }
            }

            lines.Add(line);
        }

        return lines;
    }

    /// <summary>Largest rectangle with the shape of <paramref name="source"/> that fits in <paramref name="box"/>, centered.</summary>
    private static SKRect Fit(SKRect source, SKRect box)
    {
        var scale = Math.Min(box.Width / source.Width, box.Height / source.Height);
        var width = source.Width * scale;
        var height = source.Height * scale;
        return SKRect.Create(box.MidX - width / 2, box.MidY - height / 2, width, height);
    }

    private static SKRect Lerp(SKRect a, SKRect b, float p) => new(
        a.Left + (b.Left - a.Left) * p,
        a.Top + (b.Top - a.Top) * p,
        a.Right + (b.Right - a.Right) * p,
        a.Bottom + (b.Bottom - a.Bottom) * p);

    private static float Progress(float t, float start, float length) =>
        length <= 0 ? 1 : Math.Clamp((t - start) / length, 0, 1);

    private static float EaseOut(float p) => 1 - (1 - p) * (1 - p) * (1 - p);

    private static float EaseInOut(float p) => p < 0.5f ? 4 * p * p * p : 1 - MathF.Pow(-2 * p + 2, 3) / 2;

    private static SKColor Mix(SKColor a, SKColor b, float amount) => new(
        (byte)(a.Red + (b.Red - a.Red) * amount),
        (byte)(a.Green + (b.Green - a.Green) * amount),
        (byte)(a.Blue + (b.Blue - a.Blue) * amount));
}
