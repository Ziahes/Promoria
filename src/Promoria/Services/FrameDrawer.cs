using Promoria.Models;
using SkiaSharp;

namespace Promoria.Services;

/// <summary>Shape of the video and where things go in it.</summary>
public sealed record VideoFormat(
    string Id, int Width, int Height,
    float HeaderY, float LogoSize, float NameSize,
    float TextTop, float TextSize, float TextSizeAlone, float TextGap,
    float ImageMargin, float BottomMargin, float OutroLogoSize)
{
    // Vertical keeps clear of what TikTok, Reels and Shorts draw on top: tabs at the top, buttons on the right
    // and the description at the bottom.
    public static VideoFormat Vertical { get; } = new("9:16", 1080, 1920, 230, 80, 50, 360, 76, 100, 50, 110, 400, 300);
    public static VideoFormat Square { get; } = new("1:1", 1080, 1080, 90, 64, 42, 170, 62, 88, 40, 60, 60, 240);
    public static VideoFormat Wide { get; } = new("16:9", 1920, 1080, 80, 60, 40, 145, 62, 96, 36, 160, 50, 240);

    public static IReadOnlyList<VideoFormat> All { get; } = [Vertical, Square, Wide];

    public static VideoFormat FromId(string? id) => All.FirstOrDefault(f => f.Id == id) ?? Vertical;
}

/// <summary>Look of the video. Ids are stored in the project.</summary>
public static class VideoStyles
{
    public const string Modern = "modern";
    public const string Minimal = "minimal";
    public const string Neon = "neon";
    public const string Gradient = "gradient";

    public static IReadOnlyList<string> All { get; } = [Modern, Minimal, Neon, Gradient];
}

/// <summary>How one scene gives way to the next. Ids are stored in the project.</summary>
public static class Transitions
{
    public const string Fade = "fade";
    public const string Slide = "slide";
    public const string Zoom = "zoom";
    public const string Cut = "cut";

    public static IReadOnlyList<string> All { get; } = [Fade, Slide, Zoom, Cut];
}

/// <summary>What moves behind the scenes.</summary>
public static class Backgrounds
{
    public const string Still = "still";
    public const string Flow = "flow";
    public const string Particles = "particles";
    public const string Lights = "lights";
}

/// <summary>How the text at the top of each scene appears.</summary>
public static class TextAnimations
{
    public const string Rise = "rise";
    public const string Typewriter = "typewriter";
    public const string Words = "words";
    public const string Slide = "slide";
    public const string Bounce = "bounce";
}

/// <summary>What one scene shows, copied from the project so drawing never touches the live UI objects.</summary>
public sealed record SceneContent(
    string? ImagePath, string Text, double Duration, IReadOnlyList<FocusArea> Focus, bool IsOutro, bool IsIntro = false);

/// <summary>Everything one video shows.</summary>
public sealed record VideoContent(
    VideoFormat Format, string Style, string Transition, string TextAnimation, string Background,
    bool DeviceFrame, bool Highlight, bool Cursor,
    string AppName, string AccentColor, string? LogoPath, string Link, IReadOnlyList<SceneContent> Scenes)
{
    /// <summary>Length of the opening scene with the logo.</summary>
    public const double IntroSeconds = 2.2;

    public double TotalSeconds => Scenes.Sum(s => s.Duration);

    /// <summary>True when the first scene is the opening with the logo, which is not one of the project's scenes.</summary>
    public bool HasIntro => Scenes.Count > 0 && Scenes[0].IsIntro;

    public static VideoContent From(PromoProject project)
    {
        var scenes = project.Scenes
            .Select(s => new SceneContent(s.ImagePath, s.Text, (double)Math.Max(0.5m, s.Duration), s.FocusAreas.ToList(), s.IsOutro))
            .ToList();

        // The opening needs something to show: the logo, the name or both.
        if (project.Intro && (!string.IsNullOrEmpty(project.LogoPath) || project.AppName.Trim().Length > 0))
            scenes.Insert(0, new SceneContent(null, "", IntroSeconds, [], IsOutro: false, IsIntro: true));

        return new VideoContent(
            VideoFormat.FromId(project.Format),
            project.Style,
            project.Transition,
            project.TextAnimation,
            project.Background,
            project.DeviceFrame,
            project.Highlight,
            project.Cursor,
            project.AppName.Trim(),
            project.AccentColor,
            project.LogoPath,
            project.Link.Trim(),
            scenes);
    }
}

/// <summary>Decoded images, kept so the same screenshot is not decoded again for every frame.</summary>
public sealed class BitmapCache(int clipWidth = 1920) : IDisposable
{
    private readonly Dictionary<string, SKBitmap?> _bitmaps = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, ClipReader?> _clips = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The image at <paramref name="path"/>; for a video clip, its frame at <paramref name="seconds"/>.</summary>
    public SKBitmap? Get(string? path, double seconds = 0)
    {
        if (string.IsNullOrWhiteSpace(path))
            return null;

        if (VideoClips.IsVideo(path))
        {
            if (!_clips.TryGetValue(path, out var clip))
                _clips[path] = clip = File.Exists(path) ? ClipReader.Open(path, clipWidth) : null;
            return clip?.Frame(seconds);
        }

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
        foreach (var clip in _clips.Values)
            clip?.Dispose();
        _clips.Clear();
    }
}

/// <summary>
/// Draws the frames of the video: background, logo and name at the top, the caption, and the screenshot,
/// which zooms into the scene's focus area. The style decides colors and type; the transition decides how
/// scenes enter and leave.
/// </summary>
public sealed class FrameDrawer(BitmapCache cache)
{
    private const float SideMargin = 70;
    private const float TransitionLength = 0.35f;

    private static readonly SKTypeface Bold = Typeface("Segoe UI", SKFontStyleWeight.Bold);
    private static readonly SKTypeface SemiBold = Typeface("Segoe UI", SKFontStyleWeight.SemiBold);
    private static readonly SKTypeface Black = Typeface("Segoe UI", SKFontStyleWeight.Black);
    private static readonly SKTypeface Condensed = Typeface("Bahnschrift", SKFontStyleWeight.Bold);

    // Set at the start of every frame. One drawer is never shared between threads.
    private SKTypeface _typeface = Bold;
    private SKColor _textColor = SKColors.White;
    private SKColor _accent;
    private string _style = VideoStyles.Modern;
    private bool _deviceFrame;
    private bool _highlight;
    private bool _cursor;
    private string _textAnimation = TextAnimations.Rise;
    private float _unit = 3;

    /// <summary>Draws one frame. <paramref name="sceneIndex"/> can be -1 to draw only the background.</summary>
    public void Draw(SKCanvas canvas, VideoContent video, int sceneIndex, double time)
    {
        var f = video.Format;
        _accent = SKColor.TryParse(video.AccentColor, out var parsed) ? parsed : new SKColor(0x8B, 0x5C, 0xF6);
        _style = video.Style;
        _deviceFrame = video.DeviceFrame;
        _highlight = video.Highlight;
        _cursor = video.Cursor;
        _textAnimation = video.TextAnimation;
        _unit = Math.Min(f.Width, f.Height) / 360f;
        (_typeface, _textColor) = _style switch
        {
            VideoStyles.Minimal => (SemiBold, new SKColor(0x17, 0x14, 0x1F)),
            VideoStyles.Neon => (Condensed, SKColors.White),
            VideoStyles.Gradient => (Black, SKColors.White),
            _ => (Bold, SKColors.White),
        };

        var logo = cache.Get(video.LogoPath);
        var scene = sceneIndex >= 0 && sceneIndex < video.Scenes.Count ? video.Scenes[sceneIndex] : null;

        DrawBackground(canvas, f);

        // Moving backgrounds run on the video's clock, so they flow on across scene changes.
        var clock = time;
        for (var i = 0; i < sceneIndex && i < video.Scenes.Count; i++)
            clock += video.Scenes[i].Duration;
        DrawMovingBackground(canvas, f, video.Background, (float)clock);

        if (scene is null)
        {
            DrawHeader(canvas, f, video.AppName, logo);
            return;
        }

        var t = (float)time;
        var duration = (float)scene.Duration;

        if (!scene.IsOutro && !scene.IsIntro)
            DrawHeader(canvas, f, video.AppName, logo);

        // The scene's content moves with the transition; background and header stay put.
        var restore = canvas.Save();
        var opacity = ApplyTransition(canvas, f, video.Transition, t, duration);
        if (opacity < 1)
        {
            // Skia copies the paint when the layer is created, so it can be disposed right away.
            using var layer = new SKPaint { Color = SKColors.White.WithAlpha((byte)(255 * opacity)) };
            canvas.SaveLayer(layer);
        }

        if (scene.IsIntro)
            DrawIntro(canvas, f, video, logo, t);
        else if (scene.IsOutro)
            DrawOutro(canvas, f, video, scene, logo, t);
        else
            DrawScene(canvas, f, scene, t, duration);

        canvas.RestoreToCount(restore);

        if (video.Transition == Transitions.Fade)
        {
            var fade = Math.Max(1 - t / TransitionLength, 1 - (duration - t) / TransitionLength);
            if (fade > 0)
            {
                using var black = new SKPaint { Color = SKColors.Black.WithAlpha((byte)(255 * Math.Min(1, fade))) };
                canvas.DrawRect(0, 0, f.Width, f.Height, black);
            }
        }
    }

    /// <summary>Moves or scales the canvas for the scene entering and leaving. Returns the opacity to draw with.</summary>
    private static float ApplyTransition(SKCanvas canvas, VideoFormat f, string transition, float t, float duration)
    {
        var enter = Progress(t, 0, TransitionLength);
        var leave = Progress(t, duration - TransitionLength, TransitionLength);

        switch (transition)
        {
            case Transitions.Slide:
                canvas.Translate((1 - EaseOut(enter)) * f.Width - EaseIn(leave) * f.Width, 0);
                return 1;

            case Transitions.Zoom:
                var scale = 1 + 0.12f * (1 - EaseOut(enter)) - 0.08f * EaseIn(leave);
                canvas.Scale(scale, scale, f.Width / 2f, f.Height / 2f);
                return Math.Min(EaseOut(enter), 1 - leave);

            default:
                return 1;
        }
    }

    private void DrawScene(SKCanvas canvas, VideoFormat f, SceneContent scene, float t, float duration)
    {
        // A clip plays from the start of its scene.
        var image = cache.Get(scene.ImagePath, t);
        var textBottom = f.TextTop;

        if (!string.IsNullOrWhiteSpace(scene.Text))
        {
            var size = image is null ? f.TextSizeAlone : f.TextSize;
            var lines = Wrap(scene.Text, size, TextWidth(f));
            var lineHeight = size * 1.18f;
            var top = image is null ? SafeMiddle(f) - lines.Count * lineHeight / 2 : f.TextTop;

            DrawCaption(canvas, f, lines, size, top, lineHeight, t);

            textBottom = top + lines.Count * lineHeight;
        }

        if (image is not null)
        {
            var top = textBottom + f.TextGap;
            var box = new SKRect(f.ImageMargin, top, f.Width - f.ImageMargin, f.Height - f.BottomMargin);

            // When the window grows it may leave the video at the sides and bottom, but never covers the caption or header.
            var hasText = !string.IsNullOrWhiteSpace(scene.Text);
            var visible = new SKRect(0, hasText ? textBottom + f.TextGap * 0.4f : f.HeaderY + f.LogoSize * 0.6f, f.Width, f.Height);
            DrawScreenshot(canvas, image, box, visible, scene.Focus, t, duration);
        }
    }

    /// <summary>
    /// Opening scene: the logo spins in with a ring bursting out of it and a gleam across it, then the app name rises
    /// below. Without a logo, the name alone.
    /// </summary>
    private void DrawIntro(SKCanvas canvas, VideoFormat f, VideoContent video, SKBitmap? logo, float t)
    {
        const float nameSize = 104;
        var logoSize = logo is null ? 0 : f.OutroLogoSize * 1.1f;
        var hasName = video.AppName.Length > 0;
        var height = logoSize + (hasName ? (logoSize > 0 ? 56 : 0) + nameSize : 0);
        var top = SafeMiddle(f) - height / 2;

        if (logo is not null)
        {
            var center = new SKPoint(f.Width / 2f, top + logoSize / 2);

            // A ring in the accent colour bursts out as the logo lands.
            var burst = Progress(t, 0.2f, 0.8f);
            if (burst is > 0 and < 1)
            {
                using var ring = new SKPaint
                {
                    IsAntialias = true,
                    Style = SKPaintStyle.Stroke,
                    StrokeWidth = 14 * (1 - burst) + 2,
                    Color = _accent.WithAlpha((byte)(220 * (1 - burst))),
                };
                canvas.DrawCircle(center, logoSize * (0.55f + 0.75f * EaseOut(burst)), ring);
            }

            var pop = EaseOutBack(Progress(t, 0, 0.65f));
            var size = logoSize * (0.3f + 0.7f * pop);
            var rect = SKRect.Create(center.X - size / 2, center.Y - size / 2, size, size);
            var shape = new SKRoundRect(rect, size * 0.22f);
            var opacity = Math.Clamp(Progress(t, 0, 0.3f), 0, 1);

            canvas.Save();
            canvas.RotateDegrees(-12 * (1 - EaseOut(Progress(t, 0, 0.65f))), center.X, center.Y);
            if (_style == VideoStyles.Neon)
                DrawGlow(canvas, shape, opacity);
            else
                DrawShadowOrGlow(canvas, shape, opacity);
            DrawRounded(canvas, logo, new SKRect(0, 0, logo.Width, logo.Height), rect, size * 0.22f, (byte)(255 * opacity));

            // A gleam of light sweeps across the logo once it has landed.
            var shine = Progress(t, 0.75f, 0.55f);
            if (shine is > 0 and < 1)
            {
                canvas.Save();
                canvas.ClipRoundRect(shape, antialias: true);
                var x = rect.Left - rect.Width * 0.6f + rect.Width * 2.2f * EaseInOut(shine);
                using var gleam = new SKPaint
                {
                    Shader = SKShader.CreateLinearGradient(
                        new SKPoint(x - rect.Width * 0.25f, rect.Top), new SKPoint(x + rect.Width * 0.25f, rect.Bottom),
                        [SKColors.White.WithAlpha(0), SKColors.White.WithAlpha(150), SKColors.White.WithAlpha(0)],
                        SKShaderTileMode.Clamp),
                };
                canvas.DrawRect(rect, gleam);
                canvas.Restore();
            }

            canvas.Restore();
            top += logoSize + 56;
        }

        if (hasName)
        {
            var p = EaseOut(Progress(t, logo is null ? 0.1f : 0.5f, 0.55f));
            DrawCentered(canvas, f, video.AppName, nameSize, top + nameSize * 0.85f + (1 - p) * 36, p);
        }
    }

    /// <summary>Closing scene: the logo pops in, then the name, the scene's text and the link in a pill.</summary>
    private void DrawOutro(SKCanvas canvas, VideoFormat f, VideoContent video, SceneContent scene, SKBitmap? logo, float t)
    {
        const float nameSize = 92;
        const float textSize = 56;
        const float linkSize = 42;

        var logoSize = logo is null ? 0 : f.OutroLogoSize;
        List<string> lines = string.IsNullOrWhiteSpace(scene.Text) ? [] : Wrap(scene.Text, textSize, TextWidth(f));
        var hasName = video.AppName.Length > 0;
        var hasLink = video.Link.Length > 0;

        // Total height of everything, to center it as a group.
        var height = logoSize
            + (hasName ? (logoSize > 0 ? 50 : 0) + nameSize : 0)
            + (lines.Count > 0 ? 36 + lines.Count * textSize * 1.2f : 0)
            + (hasLink ? 56 + linkSize + 40 : 0);
        var y = SafeMiddle(f) - height / 2;

        if (logo is not null)
        {
            var pop = EaseOutBack(Progress(t, 0.05f, 0.6f));
            var size = logoSize * pop;
            var rect = SKRect.Create((f.Width - size) / 2, y + (logoSize - size) / 2, size, size);
            if (_style == VideoStyles.Neon)
                DrawGlow(canvas, new SKRoundRect(rect, size * 0.22f), Math.Clamp(pop, 0, 1));
            DrawRounded(canvas, logo, new SKRect(0, 0, logo.Width, logo.Height), rect, size * 0.22f, (byte)(255 * Math.Clamp(pop, 0, 1)));
            y += logoSize + 50;
        }

        if (hasName)
        {
            var p = EaseOut(Progress(t, 0.3f, 0.5f));
            DrawCentered(canvas, f, video.AppName, nameSize, y + nameSize * 0.85f + (1 - p) * 30, p);
            y += nameSize;
        }

        if (lines.Count > 0)
        {
            y += 36;
            var p = EaseOut(Progress(t, 0.5f, 0.5f));
            foreach (var line in lines)
            {
                DrawCentered(canvas, f, line, textSize, y + textSize * 0.9f + (1 - p) * 30, p * 0.86f);
                y += textSize * 1.2f;
            }
        }

        if (hasLink)
        {
            y += 56;
            var p = EaseOut(Progress(t, 0.7f, 0.5f));
            using var paint = TextPaint(linkSize, (byte)(255 * p), SKColors.White);
            var width = paint.MeasureText(video.Link);
            var pill = SKRect.Create((f.Width - width) / 2 - 36, y + (1 - p) * 30, width + 72, linkSize + 40);
            using var fill = new SKPaint { IsAntialias = true, Color = _accent.WithAlpha((byte)(255 * p)) };
            canvas.DrawRoundRect(new SKRoundRect(pill, pill.Height / 2), fill);
            canvas.DrawText(video.Link, pill.Left + 36, pill.Top + 20 + linkSize * 0.82f, paint);
        }
    }

    private void DrawBackground(SKCanvas canvas, VideoFormat f)
    {
        var full = new SKRect(0, 0, f.Width, f.Height);
        var reach = Math.Max(f.Width, f.Height);

        switch (_style)
        {
            case VideoStyles.Minimal:
                canvas.Clear(new SKColor(0xF5, 0xF4, 0xF8));
                FillGradient(canvas, full, SKShader.CreateRadialGradient(new SKPoint(f.Width / 2f, 0), reach * 0.6f,
                    [_accent.WithAlpha(40), _accent.WithAlpha(0)], SKShaderTileMode.Clamp));
                break;

            case VideoStyles.Neon:
                canvas.Clear(new SKColor(0x07, 0x06, 0x0B));
                FillGradient(canvas, full, SKShader.CreateRadialGradient(new SKPoint(0, 0), reach * 0.55f,
                    [_accent.WithAlpha(120), _accent.WithAlpha(0)], SKShaderTileMode.Clamp));
                FillGradient(canvas, full, SKShader.CreateRadialGradient(new SKPoint(f.Width, f.Height), reach * 0.55f,
                    [_accent.WithAlpha(90), _accent.WithAlpha(0)], SKShaderTileMode.Clamp));
                break;

            case VideoStyles.Gradient:
                var start = Mix(_accent, SKColors.Black, 0.15f);
                var end = Mix(ShiftHue(_accent, 45), SKColors.Black, 0.25f);
                FillGradient(canvas, full, SKShader.CreateLinearGradient(new SKPoint(0, 0), new SKPoint(f.Width, f.Height),
                    [start, end], SKShaderTileMode.Clamp));
                // A little darker at the bottom so white text and screenshots stand out.
                FillGradient(canvas, full, SKShader.CreateLinearGradient(new SKPoint(0, f.Height * 0.4f), new SKPoint(0, f.Height),
                    [SKColors.Black.WithAlpha(0), SKColors.Black.WithAlpha(90)], SKShaderTileMode.Clamp));
                break;

            default:
                FillGradient(canvas, full, SKShader.CreateLinearGradient(new SKPoint(0, 0), new SKPoint(0, f.Height),
                    [Mix(_accent, SKColors.Black, 0.55f), new SKColor(10, 9, 14)], SKShaderTileMode.Clamp));
                FillGradient(canvas, full, SKShader.CreateRadialGradient(new SKPoint(f.Width / 2f, 0), reach * 0.5f,
                    [_accent.WithAlpha(110), _accent.WithAlpha(0)], SKShaderTileMode.Clamp));
                break;
        }
    }

    // Fixed positions for the moving backgrounds, the same in every frame and every video.
    private static readonly (float X, float Y, float Size, float Speed, float Phase)[] Specks = MakeSpecks(46, 11);
    private static readonly (float X, float Y, float Size, float Speed, float Phase)[] Bokeh = MakeSpecks(12, 23);

    private static (float, float, float, float, float)[] MakeSpecks(int count, int seed)
    {
        var random = new Random(seed);
        return Enumerable.Range(0, count)
            .Select(_ => ((float)random.NextDouble(), (float)random.NextDouble(), (float)random.NextDouble(),
                0.5f + (float)random.NextDouble(), (float)(random.NextDouble() * Math.PI * 2)))
            .ToArray();
    }

    /// <summary>Slow movement over the style's background: flowing colour, rising particles or soft lights.</summary>
    private void DrawMovingBackground(SKCanvas canvas, VideoFormat f, string background, float clock)
    {
        var reach = Math.Max(f.Width, f.Height);
        var light = _style == VideoStyles.Minimal;
        var second = ShiftHue(_accent, 45);

        switch (background)
        {
            case Backgrounds.Flow:
            {
                // Big soft blobs of colour that drift on slow loops.
                (SKColor Color, float Ax, float Ay, float Fx, float Fy, float Phase)[] blobs =
                [
                    (_accent, 0.35f, 0.25f, 0.11f, 0.08f, 0),
                    (second, 0.3f, 0.3f, 0.07f, 0.12f, 2.1f),
                    (Mix(_accent, SKColors.White, 0.3f), 0.25f, 0.2f, 0.09f, 0.06f, 4.2f),
                ];
                foreach (var (color, ax, ay, fx, fy, phase) in blobs)
                {
                    var center = new SKPoint(
                        f.Width * (0.5f + ax * MathF.Sin(clock * fx * MathF.Tau + phase)),
                        f.Height * (0.5f + ay * MathF.Cos(clock * fy * MathF.Tau + phase * 1.3f)));
                    using var paint = new SKPaint
                    {
                        Shader = SKShader.CreateRadialGradient(center, reach * 0.42f,
                            [color.WithAlpha((byte)(light ? 45 : 85)), color.WithAlpha(0)], SKShaderTileMode.Clamp),
                    };
                    canvas.DrawRect(0, 0, f.Width, f.Height, paint);
                }

                break;
            }

            case Backgrounds.Particles:
            {
                // Small dots rising slowly and twinkling.
                using var paint = new SKPaint { IsAntialias = true };
                foreach (var (x, y, size, speed, phase) in Specks)
                {
                    var rise = (y - clock * 0.025f * speed) % 1;
                    if (rise < 0)
                        rise += 1;
                    var px = f.Width * (x + 0.02f * MathF.Sin(clock * 0.6f * speed + phase));
                    var twinkle = 0.55f + 0.45f * MathF.Sin(clock * 1.7f * speed + phase);
                    var color = size > 0.6f ? _accent : light ? Mix(_accent, SKColors.Black, 0.3f) : SKColors.White;
                    paint.Color = color.WithAlpha((byte)((light ? 90 : 130) * twinkle));
                    canvas.DrawCircle(px, f.Height * rise, _unit * (0.8f + 2.2f * size), paint);
                }

                break;
            }

            case Backgrounds.Lights:
            {
                // Large out-of-focus lights that drift and breathe.
                foreach (var (x, y, size, speed, phase) in Bokeh)
                {
                    var center = new SKPoint(
                        f.Width * (x + 0.05f * MathF.Sin(clock * 0.15f * speed + phase)),
                        f.Height * (y + 0.04f * MathF.Cos(clock * 0.12f * speed + phase)));
                    var radius = reach * (0.05f + 0.09f * size);
                    var glow = 0.6f + 0.4f * MathF.Sin(clock * 0.8f * speed + phase);
                    var color = phase > MathF.PI ? _accent : second;
                    using var paint = new SKPaint
                    {
                        IsAntialias = true,
                        Shader = SKShader.CreateRadialGradient(center, radius,
                            [color.WithAlpha((byte)((light ? 50 : 95) * glow)), color.WithAlpha((byte)((light ? 20 : 40) * glow)), color.WithAlpha(0)],
                            [0, 0.7f, 1], SKShaderTileMode.Clamp),
                    };
                    canvas.DrawCircle(center, radius, paint);
                }

                break;
            }
        }
    }

    private void DrawHeader(SKCanvas canvas, VideoFormat f, string appName, SKBitmap? logo)
    {
        if (logo is null && appName.Length == 0)
            return;

        using var paint = TextPaint(f.NameSize, 255, _textColor);
        var nameWidth = appName.Length > 0 ? paint.MeasureText(appName) : 0;
        var gap = logo is not null && nameWidth > 0 ? f.LogoSize * 0.27f : 0;
        var x = (f.Width - ((logo is null ? 0 : f.LogoSize) + gap + nameWidth)) / 2;

        if (logo is not null)
        {
            var rect = SKRect.Create(x, f.HeaderY - f.LogoSize / 2, f.LogoSize, f.LogoSize);
            DrawRounded(canvas, logo, new SKRect(0, 0, logo.Width, logo.Height), rect, f.LogoSize * 0.22f, 255);
            x += f.LogoSize + gap;
        }

        if (nameWidth > 0)
            canvas.DrawText(appName, x, f.HeaderY + f.NameSize * 0.35f, paint);
    }

    /// <summary>One line of text, centered, in the style's color. Neon adds a glow behind it.</summary>
    private void DrawCentered(SKCanvas canvas, VideoFormat f, string text, float size, float baseline, float opacity)
    {
        using var paint = TextPaint(size, 255, _textColor);
        DrawTextAt(canvas, text, size, (f.Width - paint.MeasureText(text)) / 2, baseline, opacity);
    }

    /// <summary>The scene's text, appearing with the animation chosen for the video.</summary>
    private void DrawCaption(SKCanvas canvas, VideoFormat f, List<string> lines, float size, float top, float lineHeight, float t)
    {
        float Baseline(int line) => top + line * lineHeight + size * 0.9f;
        using var measure = TextPaint(size, 255, _textColor);
        float LineX(string line) => (f.Width - measure.MeasureText(line)) / 2;

        switch (_textAnimation)
        {
            case TextAnimations.Typewriter:
            {
                // Letters appear one by one behind a blinking caret, at a pace that suits the length of the text.
                var total = lines.Sum(l => l.Length);
                var typing = Math.Clamp(total * 0.035f, 0.4f, 1.4f);
                var progress = Progress(t, 0.1f, typing);
                var shown = (int)Math.Round(total * progress);
                for (var i = 0; i < lines.Count; i++)
                {
                    var count = Math.Clamp(shown, 0, lines[i].Length);
                    shown -= lines[i].Length;
                    var x = LineX(lines[i]);
                    if (count > 0)
                        DrawTextAt(canvas, lines[i][..count], size, x, Baseline(i), 1);

                    var typingHere = count < lines[i].Length || i == lines.Count - 1;
                    var blinkOn = progress < 1 || MathF.Sin(t * MathF.PI * 3) > 0;
                    if (typingHere && (count > 0 || i == 0) && progress > 0 && blinkOn && t < 0.1f + typing + 1.2f)
                    {
                        using var caret = new SKPaint { IsAntialias = true, Color = _accent };
                        var caretX = x + measure.MeasureText(lines[i][..count]) + size * 0.06f;
                        canvas.DrawRect(SKRect.Create(caretX, Baseline(i) - size * 0.78f, size * 0.07f, size * 0.9f), caret);
                    }

                    if (typingHere)
                        break;
                }

                break;
            }

            case TextAnimations.Words:
            {
                // Each word rises into place a moment after the one before.
                var index = 0;
                for (var i = 0; i < lines.Count; i++)
                {
                    var x = LineX(lines[i]);
                    var start = 0;
                    foreach (var word in lines[i].Split(' '))
                    {
                        var p = EaseOut(Progress(t, 0.1f + index * 0.06f, 0.35f));
                        if (p > 0 && word.Length > 0)
                            DrawTextAt(canvas, word, size, x + measure.MeasureText(lines[i][..start]), Baseline(i) + (1 - p) * 18, p);
                        start += word.Length + 1;
                        index++;
                    }
                }

                break;
            }

            case TextAnimations.Slide:
                for (var i = 0; i < lines.Count; i++)
                {
                    var p = EaseOut(Progress(t, 0.1f + i * 0.08f, 0.5f));
                    DrawTextAt(canvas, lines[i], size, LineX(lines[i]) - (1 - p) * f.Width * 0.12f, Baseline(i), p);
                }

                break;

            case TextAnimations.Bounce:
                for (var i = 0; i < lines.Count; i++)
                {
                    var p = Progress(t, 0.1f + i * 0.08f, 0.55f);
                    var grow = 0.5f + 0.5f * EaseOutBack(p);
                    canvas.Save();
                    canvas.Scale(grow, grow, f.Width / 2f, Baseline(i) - size * 0.35f);
                    DrawTextAt(canvas, lines[i], size, LineX(lines[i]), Baseline(i), Math.Clamp(p * 2, 0, 1));
                    canvas.Restore();
                }

                break;

            default:
            {
                var p = EaseOut(Progress(t, 0.1f, 0.5f));
                for (var i = 0; i < lines.Count; i++)
                    DrawTextAt(canvas, lines[i], size, LineX(lines[i]), Baseline(i) + (1 - p) * 40, p);
                break;
            }
        }
    }

    private void DrawTextAt(SKCanvas canvas, string text, float size, float x, float baseline, float opacity)
    {
        using var paint = TextPaint(size, (byte)(255 * opacity), _textColor);

        if (_style == VideoStyles.Neon)
        {
            using var glow = TextPaint(size, (byte)(230 * opacity), _accent);
            glow.MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, size * 0.18f);
            canvas.DrawText(text, x, baseline, glow);
        }

        canvas.DrawText(text, x, baseline, paint);
    }

    /// <summary>When the camera starts moving to one focus area, and for how long.</summary>
    private readonly record struct CameraMove(float Start, float Length)
    {
        public float End => Start + Length;
    }

    /// <summary>
    /// The camera's timetable: it waits on the whole window, moves in to the first area, then shares the rest of the
    /// scene between the other areas, staying a moment on each one.
    /// </summary>
    private List<CameraMove> PlanMoves(int count, float duration)
    {
        // With the highlight or the cursor on, the camera waits a little so they can be seen first.
        var zoomStart = _cursor ? Math.Min(1.6f, duration * 0.4f)
            : _highlight ? Math.Min(1.4f, duration * 0.35f)
            : Math.Min(0.7f, duration * 0.25f);
        var zoomLength = Math.Min(1.1f, duration * 0.4f);
        var moves = new List<CameraMove> { new(zoomStart, zoomLength) };
        if (count < 2)
            return moves;

        var first = moves[0].End;
        var step = Math.Max(0.3f, (duration - first - 0.35f) / (count - 1));
        var length = Math.Min(0.95f, step * 0.55f);
        for (var k = 1; k < count; k++)
            moves.Add(new CameraMove(first + (k - 1) * step + (step - length) * 0.5f, length));
        return moves;
    }

    private static SKRect AreaIn(SKRect window, FocusArea area) => SKRect.Create(
        window.Left + (float)area.X * window.Width, window.Top + (float)area.Y * window.Height,
        (float)area.Width * window.Width, (float)area.Height * window.Height);

    /// <summary>Where the window goes so one focus area fills the space, centered.</summary>
    private static SKRect ViewOf(SKRect whole, FocusArea area, SKRect box)
    {
        const float maxZoom = 3;
        var rect = AreaIn(whole, area);
        var fill = Math.Clamp(Math.Min(box.Width / rect.Width, box.Height / rect.Height), 1, maxZoom);
        return SKRect.Create(
            box.MidX - (rect.MidX - whole.Left) * fill,
            box.MidY - (rect.MidY - whole.Top) * fill,
            whole.Width * fill,
            whole.Height * fill);
    }

    private static SKRect Lerp(SKRect a, SKRect b, float e) => new(
        a.Left + (b.Left - a.Left) * e, a.Top + (b.Top - a.Top) * e,
        a.Right + (b.Right - a.Right) * e, a.Bottom + (b.Bottom - a.Bottom) * e);

    /// <summary>
    /// Shows the whole window first; then the camera moves in: the window keeps its shape and grows until the first
    /// focus area fills the space, centered, and then travels to the next areas in order. Without a focus area the
    /// window grows slowly a little.
    /// </summary>
    private void DrawScreenshot(SKCanvas canvas, SKBitmap image, SKRect box, SKRect visible, IReadOnlyList<FocusArea> areas, float t, float duration)
    {
        // With the laptop frame the screen is smaller, so the whole laptop fits where the window would go.
        var fitBox = _deviceFrame ? ScaleAround(box, 0.82f) : box;
        var whole = Fit(new SKRect(0, 0, image.Width, image.Height), fitBox);
        var moves = PlanMoves(areas.Count, duration);
        SKRect view;

        if (areas.Count > 0)
        {
            view = whole;
            for (var k = 0; k < areas.Count; k++)
            {
                var e = EaseInOut(Progress(t, moves[k].Start, moves[k].Length));
                if (e <= 0)
                    break;

                var previous = k == 0 ? whole : ViewOf(whole, areas[k - 1], box);
                view = Lerp(previous, ViewOf(whole, areas[k], box), e);

                // Between two areas the camera pulls back a little, so the viewer sees where it is going.
                if (k > 0)
                    view = ScaleAround(view, 1 - 0.12f * MathF.Sin(e * MathF.PI), box.MidX, box.MidY);
            }
        }
        else
        {
            view = ScaleAround(whole, 1 + 0.05f * Math.Clamp(t / duration, 0, 1), whole.MidX, whole.MidY);
        }

        // The window rises into place as the scene starts.
        var p = EaseOut(Progress(t, 0.25f, 0.6f));
        var dest = SKRect.Create(view.Left, view.Top + (1 - p) * 60, view.Width, view.Height);
        var scale = dest.Width / whole.Width;

        canvas.Save();
        canvas.ClipRect(visible);

        if (_deviceFrame)
        {
            DrawLaptop(canvas, image, dest, scale, p);
        }
        else
        {
            var radius = 28 * scale;
            DrawShadowOrGlow(canvas, new SKRoundRect(dest, radius), p);
            DrawRounded(canvas, image, new SKRect(0, 0, image.Width, image.Height), dest, radius, (byte)(255 * p));
        }

        if (_highlight && areas.Count > 0)
            DrawHighlight(canvas, dest, areas[0], scale, t, moves[0].Start, moves[0].Length);

        if (_cursor && areas.Count > 0)
            DrawCursor(canvas, dest, areas, moves, t);

        canvas.Restore();
    }

    private void DrawShadowOrGlow(SKCanvas canvas, SKRoundRect shape, float opacity)
    {
        if (_style == VideoStyles.Neon)
        {
            DrawGlow(canvas, shape, opacity);
            return;
        }

        var rect = shape.Rect;
        using var shadow = new SKPaint
        {
            Color = SKColors.Black.WithAlpha((byte)((_style == VideoStyles.Minimal ? 70 : 200) * opacity)),
            ImageFilter = SKImageFilter.CreateBlur(36, 36),
        };
        canvas.DrawRoundRect(new SKRoundRect(SKRect.Create(rect.Left, rect.Top + 24, rect.Width, rect.Height), shape.Radii[0].X), shadow);
    }

    /// <summary>The screenshot as the screen of a laptop: dark bezel around it and a silver base below.</summary>
    private void DrawLaptop(SKCanvas canvas, SKBitmap image, SKRect screen, float scale, float opacity)
    {
        var bezel = screen.Width * 0.022f;
        var lid = new SKRect(screen.Left - bezel, screen.Top - bezel * 1.3f, screen.Right + bezel, screen.Bottom + bezel);
        var baseHeight = screen.Width * 0.03f;
        var baseWidth = lid.Width * 1.14f;
        var deck = SKRect.Create(lid.MidX - baseWidth / 2, lid.Bottom, baseWidth, baseHeight);
        var alpha = (byte)(255 * opacity);

        // Shadow under the whole laptop.
        DrawShadowOrGlow(canvas, new SKRoundRect(new SKRect(lid.Left, lid.Top, lid.Right, deck.Bottom), bezel * 1.4f), opacity);

        // Base: brushed aluminium with a notch to open the lid.
        using (var basePaint = new SKPaint
        {
            IsAntialias = true,
            Shader = SKShader.CreateLinearGradient(new SKPoint(0, deck.Top), new SKPoint(0, deck.Bottom),
                [new SKColor(0xE2, 0xE4, 0xE9, alpha), new SKColor(0x8F, 0x94, 0x9E, alpha)], SKShaderTileMode.Clamp),
        })
        {
            var rounded = new SKRoundRect(deck);
            rounded.SetRectRadii(deck, [new SKPoint(2, 2), new SKPoint(2, 2), new SKPoint(baseHeight, baseHeight), new SKPoint(baseHeight, baseHeight)]);
            canvas.DrawRoundRect(rounded, basePaint);
        }

        using (var notch = new SKPaint { IsAntialias = true, Color = new SKColor(0x70, 0x74, 0x7D, alpha) })
        {
            var width = deck.Width * 0.12f;
            canvas.DrawRoundRect(new SKRoundRect(SKRect.Create(deck.MidX - width / 2, deck.Top, width, baseHeight * 0.35f), baseHeight * 0.3f), notch);
        }

        // Lid with its bezel and a thin edge.
        using (var lidPaint = new SKPaint { IsAntialias = true, Color = new SKColor(0x15, 0x15, 0x19, alpha) })
            canvas.DrawRoundRect(new SKRoundRect(lid, bezel * 1.2f), lidPaint);
        using (var edge = new SKPaint
        {
            IsAntialias = true,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = Math.Max(1, 1.5f * scale),
            Color = new SKColor(0x45, 0x45, 0x4E, alpha),
        })
        {
            canvas.DrawRoundRect(new SKRoundRect(lid, bezel * 1.2f), edge);
        }

        DrawRounded(canvas, image, new SKRect(0, 0, image.Width, image.Height), screen, 4 * scale, alpha);
    }

    /// <summary>
    /// A glowing frame around the focus area that pulses while the whole window is visible, with the rest a little
    /// darker, and fades out as the camera zooms in.
    /// </summary>
    private void DrawHighlight(SKCanvas canvas, SKRect dest, FocusArea focus, float scale, float t, float zoomStart, float zoomLength)
    {
        var show = Progress(t, 0.35f, 0.3f) * (1 - Progress(t, zoomStart + zoomLength * 0.25f, zoomLength * 0.4f));
        if (show <= 0)
            return;

        var pulse = 1 + 0.5f * MathF.Sin(t * MathF.PI * 2.6f);
        var pad = (8 + 4 * pulse) * scale;
        var area = SKRect.Create(
            dest.Left + (float)focus.X * dest.Width - pad, dest.Top + (float)focus.Y * dest.Height - pad,
            (float)focus.Width * dest.Width + pad * 2, (float)focus.Height * dest.Height + pad * 2);
        var ring = new SKRoundRect(area, 14 * scale);

        // Spotlight: everything else on the screenshot gets darker.
        canvas.Save();
        canvas.ClipRoundRect(ring, SKClipOperation.Difference, true);
        using (var dim = new SKPaint { Color = SKColors.Black.WithAlpha((byte)(110 * show)) })
            canvas.DrawRect(dest, dim);
        canvas.Restore();

        using (var glow = new SKPaint
        {
            IsAntialias = true,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 12 * scale,
            Color = _accent.WithAlpha((byte)(170 * show)),
            MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 14 * scale),
        })
        {
            canvas.DrawRoundRect(ring, glow);
        }

        using var line = new SKPaint
        {
            IsAntialias = true,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 5 * scale,
            Color = _accent.WithAlpha((byte)(255 * show)),
        };
        canvas.DrawRoundRect(ring, line);
    }

    /// <summary>
    /// A mouse pointer that glides from a corner of the window to the first focus area and clicks just before the
    /// camera zooms in (with a ripple in the accent color); with more areas it follows the camera to each one and
    /// clicks there too. It fades out at the end.
    /// </summary>
    private void DrawCursor(SKCanvas canvas, SKRect dest, IReadOnlyList<FocusArea> areas, List<CameraMove> moves, float t)
    {
        var firstClick = moves[0].Start - 0.1f;
        var appear = Math.Min(0.45f, firstClick * 0.3f);
        var show = Progress(t, appear, 0.2f) * (1 - Progress(t, moves[^1].End + 0.5f, 0.3f));
        if (show <= 0)
            return;

        static SKPoint Center(FocusArea a) => new((float)(a.X + a.Width / 2), (float)(a.Y + a.Height / 2));

        // First trip: origin the corner farthest origin the target, so the pointer travels across the window.
        var goal = Center(areas[0]);
        var origin = new SKPoint(goal.X > 0.5f ? 0.18f : 0.8f, goal.Y > 0.55f ? 0.2f : 0.74f);
        var m = EaseInOut(Progress(t, appear, Math.Max(0.1f, firstClick - 0.12f - appear)));
        var clicks = new List<float> { firstClick };

        // Later trips go with the camera, origin one area to the next.
        for (var k = 1; k < areas.Count; k++)
        {
            clicks.Add(moves[k].End);
            if (t < moves[k].Start)
                continue;
            origin = Center(areas[k - 1]);
            goal = Center(areas[k]);
            m = EaseInOut(Progress(t, moves[k].Start, moves[k].Length));
        }

        // A slight curve feels like a hand moving the mouse.
        var controlX = (origin.X + goal.X) / 2 + (origin.Y - goal.Y) * 0.18f;
        var controlY = (origin.Y + goal.Y) / 2 + (goal.X - origin.X) * 0.18f;
        var u = 1 - m;
        var x = u * u * origin.X + 2 * u * m * controlX + m * m * goal.X;
        var y = u * u * origin.Y + 2 * u * m * controlY + m * m * goal.Y;
        var tip = new SKPoint(dest.Left + x * dest.Width, dest.Top + y * dest.Height);

        // Click: a ring grows out of the tip and the pointer dips for a moment.
        var click = clicks.Where(c => c <= t).DefaultIfEmpty(float.MinValue).Max();
        var ripple = Progress(t, click, 0.5f);
        if (ripple is > 0 and < 1)
        {
            using var ring = new SKPaint
            {
                IsAntialias = true,
                Style = SKPaintStyle.Stroke,
                StrokeWidth = 4 * _unit * (1 - ripple) + 1,
                Color = _accent.WithAlpha((byte)(230 * (1 - ripple) * show)),
            };
            canvas.DrawCircle(tip, (4 + 22 * EaseOut(ripple)) * _unit, ring);
            using var fill = new SKPaint { IsAntialias = true, Color = _accent.WithAlpha((byte)(70 * (1 - ripple) * show)) };
            canvas.DrawCircle(tip, (4 + 14 * EaseOut(ripple)) * _unit, fill);
        }

        var press = Progress(t, click, 0.2f);
        var size = _unit * 1.25f * (1 - 0.18f * MathF.Sin(press * MathF.PI));

        using var arrow = new SKPath();
        arrow.MoveTo(0, 0);
        arrow.LineTo(0, 17);
        arrow.LineTo(4, 13.2f);
        arrow.LineTo(6.8f, 19.6f);
        arrow.LineTo(9.6f, 18.4f);
        arrow.LineTo(6.8f, 12.2f);
        arrow.LineTo(12, 12.2f);
        arrow.Close();

        canvas.Save();
        canvas.Translate(tip.X, tip.Y);
        canvas.Scale(size);
        using (var shadow = new SKPaint
        {
            IsAntialias = true,
            Color = SKColors.Black.WithAlpha((byte)(110 * show)),
            MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 1.6f),
        })
        {
            canvas.Save();
            canvas.Translate(0.8f, 1.4f);
            canvas.DrawPath(arrow, shadow);
            canvas.Restore();
        }

        using (var body = new SKPaint { IsAntialias = true, Color = SKColors.White.WithAlpha((byte)(255 * show)) })
            canvas.DrawPath(arrow, body);
        using (var outline = new SKPaint
        {
            IsAntialias = true,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 1.2f,
            StrokeJoin = SKStrokeJoin.Round,
            Color = new SKColor(0x10, 0x10, 0x14, (byte)(255 * show)),
        })
        {
            canvas.DrawPath(arrow, outline);
        }

        canvas.Restore();
    }

    /// <summary>Neon outline: a blurred ring in the accent color around the shape.</summary>
    private void DrawGlow(SKCanvas canvas, SKRoundRect shape, float opacity)
    {
        using var glow = new SKPaint
        {
            IsAntialias = true,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 10,
            Color = _accent.WithAlpha((byte)(220 * opacity)),
            MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 22),
        };
        canvas.DrawRoundRect(shape, glow);
    }

    private static void DrawRounded(SKCanvas canvas, SKBitmap bitmap, SKRect source, SKRect dest, float radius, byte alpha)
    {
        using var paint = new SKPaint { IsAntialias = true, FilterQuality = SKFilterQuality.High, Color = SKColors.White.WithAlpha(alpha) };
        canvas.Save();
        canvas.ClipRoundRect(new SKRoundRect(dest, radius), SKClipOperation.Intersect, true);
        canvas.DrawBitmap(bitmap, source, dest, paint);
        canvas.Restore();
    }

    private static void FillGradient(SKCanvas canvas, SKRect rect, SKShader shader)
    {
        using var paint = new SKPaint { Shader = shader };
        canvas.DrawRect(rect, paint);
    }

    private SKPaint TextPaint(float size, byte alpha, SKColor color) => new()
    {
        Typeface = _typeface,
        TextSize = size,
        IsAntialias = true,
        Color = color.WithAlpha(alpha),
    };

    /// <summary>Splits the text into lines that fit the width. Line breaks typed by the user are kept.</summary>
    private List<string> Wrap(string text, float size, float maxWidth)
    {
        using var paint = TextPaint(size, 255, _textColor);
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

    /// <summary>Text never gets closer to the sides than the screenshots do.</summary>
    private static float TextWidth(VideoFormat f) => f.Width - Math.Max(SideMargin, f.ImageMargin) * 2;

    /// <summary>Middle of the area apps do not cover: between the header and the bottom margin.</summary>
    private static float SafeMiddle(VideoFormat f) => (f.HeaderY - f.LogoSize / 2 + f.Height - f.BottomMargin) / 2;

    private static SKTypeface Typeface(string family, SKFontStyleWeight weight) =>
        SKTypeface.FromFamilyName(family, weight, SKFontStyleWidth.Normal, SKFontStyleSlant.Upright) ?? SKTypeface.Default;

    private static SKRect ScaleAround(SKRect rect, float factor) =>
        SKRect.Create(rect.MidX - rect.Width * factor / 2, rect.MidY - rect.Height * factor / 2, rect.Width * factor, rect.Height * factor);

    /// <summary>Scales a rectangle around any point, as a camera zooming towards that point would.</summary>
    private static SKRect ScaleAround(SKRect rect, float factor, float x, float y) => new(
        x + (rect.Left - x) * factor, y + (rect.Top - y) * factor,
        x + (rect.Right - x) * factor, y + (rect.Bottom - y) * factor);

    /// <summary>Largest rectangle with the shape of <paramref name="source"/> that fits in <paramref name="box"/>, centered.</summary>
    private static SKRect Fit(SKRect source, SKRect box)
    {
        var scale = Math.Min(box.Width / source.Width, box.Height / source.Height);
        var width = source.Width * scale;
        var height = source.Height * scale;
        return SKRect.Create(box.MidX - width / 2, box.MidY - height / 2, width, height);
    }

    private static float Progress(float t, float start, float length) =>
        length <= 0 ? 1 : Math.Clamp((t - start) / length, 0, 1);

    private static float EaseOut(float p) => 1 - (1 - p) * (1 - p) * (1 - p);

    private static float EaseIn(float p) => p * p * p;

    private static float EaseOutBack(float p)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1;
        return 1 + c3 * MathF.Pow(p - 1, 3) + c1 * MathF.Pow(p - 1, 2);
    }

    private static float EaseInOut(float p) => p < 0.5f ? 4 * p * p * p : 1 - MathF.Pow(-2 * p + 2, 3) / 2;

    private static SKColor Mix(SKColor a, SKColor b, float amount) => new(
        (byte)(a.Red + (b.Red - a.Red) * amount),
        (byte)(a.Green + (b.Green - a.Green) * amount),
        (byte)(a.Blue + (b.Blue - a.Blue) * amount));

    private static SKColor ShiftHue(SKColor color, float degrees)
    {
        color.ToHsv(out var hue, out var saturation, out var value);
        return SKColor.FromHsv((hue + degrees) % 360, saturation, value);
    }
}
