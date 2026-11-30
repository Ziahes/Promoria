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

/// <summary>What one scene shows, copied from the project so drawing never touches the live UI objects.</summary>
public sealed record SceneContent(string? ImagePath, string Text, double Duration, FocusArea? Focus, bool IsOutro);

/// <summary>Everything one video shows.</summary>
public sealed record VideoContent(
    VideoFormat Format, string Style, string Transition, bool DeviceFrame, bool Highlight, bool Cursor,
    string AppName, string AccentColor, string? LogoPath, string Link, IReadOnlyList<SceneContent> Scenes)
{
    public double TotalSeconds => Scenes.Sum(s => s.Duration);

    public static VideoContent From(PromoProject project) => new(
        VideoFormat.FromId(project.Format),
        project.Style,
        project.Transition,
        project.DeviceFrame,
        project.Highlight,
        project.Cursor,
        project.AppName.Trim(),
        project.AccentColor,
        project.LogoPath,
        project.Link.Trim(),
        project.Scenes.Select(s => new SceneContent(s.ImagePath, s.Text, (double)Math.Max(0.5m, s.Duration), s.Focus, s.IsOutro)).ToList());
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

        if (scene is null)
        {
            DrawHeader(canvas, f, video.AppName, logo);
            return;
        }

        var t = (float)time;
        var duration = (float)scene.Duration;

        if (!scene.IsOutro)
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

        if (scene.IsOutro)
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
        var image = cache.Get(scene.ImagePath);
        var textBottom = f.TextTop;

        if (!string.IsNullOrWhiteSpace(scene.Text))
        {
            var size = image is null ? f.TextSizeAlone : f.TextSize;
            var lines = Wrap(scene.Text, size, TextWidth(f));
            var lineHeight = size * 1.18f;
            var top = image is null ? SafeMiddle(f) - lines.Count * lineHeight / 2 : f.TextTop;

            var p = EaseOut(Progress(t, 0.1f, 0.5f));
            var y = top + (1 - p) * 40;
            for (var i = 0; i < lines.Count; i++)
                DrawCentered(canvas, f, lines[i], size, y + i * lineHeight + size * 0.9f, p);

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
        using var paint = TextPaint(size, (byte)(255 * opacity), _textColor);
        var x = (f.Width - paint.MeasureText(text)) / 2;

        if (_style == VideoStyles.Neon)
        {
            using var glow = TextPaint(size, (byte)(230 * opacity), _accent);
            glow.MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, size * 0.18f);
            canvas.DrawText(text, x, baseline, glow);
        }

        canvas.DrawText(text, x, baseline, paint);
    }

    /// <summary>
    /// Shows the whole window first; then the camera moves in: the window keeps its shape and grows until the
    /// focus area fills the space, centered. Without a focus area the window grows slowly a little.
    /// </summary>
    private void DrawScreenshot(SKCanvas canvas, SKBitmap image, SKRect box, SKRect visible, FocusArea? focus, float t, float duration)
    {
        const float maxZoom = 3;

        // With the laptop frame the screen is smaller, so the whole laptop fits where the window would go.
        var fitBox = _deviceFrame ? ScaleAround(box, 0.82f) : box;
        var whole = Fit(new SKRect(0, 0, image.Width, image.Height), fitBox);

        // With the highlight or the cursor on, the camera waits a little so they can be seen first.
        var zoomStart = _cursor ? Math.Min(1.6f, duration * 0.4f)
            : _highlight ? Math.Min(1.4f, duration * 0.35f)
            : Math.Min(0.7f, duration * 0.25f);
        var zoomLength = Math.Min(1.1f, duration * 0.4f);
        float scale;
        SKPoint anchor, target;

        if (focus is not null)
        {
            var area = SKRect.Create(
                whole.Left + (float)focus.X * whole.Width, whole.Top + (float)focus.Y * whole.Height,
                (float)focus.Width * whole.Width, (float)focus.Height * whole.Height);
            var fill = Math.Clamp(Math.Min(box.Width / area.Width, box.Height / area.Height), 1, maxZoom);
            var e = EaseInOut(Progress(t, zoomStart, zoomLength));

            scale = 1 + (fill - 1) * e;
            anchor = new SKPoint(area.MidX, area.MidY);
            target = new SKPoint(anchor.X + (box.MidX - anchor.X) * e, anchor.Y + (box.MidY - anchor.Y) * e);
        }
        else
        {
            scale = 1 + 0.05f * Math.Clamp(t / duration, 0, 1);
            anchor = target = new SKPoint(whole.MidX, whole.MidY);
        }

        // The anchor point of the window moves to the target while everything around it scales.
        var p = EaseOut(Progress(t, 0.25f, 0.6f));
        var dest = SKRect.Create(
            target.X - (anchor.X - whole.Left) * scale,
            target.Y - (anchor.Y - whole.Top) * scale + (1 - p) * 60,
            whole.Width * scale,
            whole.Height * scale);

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

        if (_highlight && focus is not null)
            DrawHighlight(canvas, dest, focus, scale, t, zoomStart, zoomLength);

        if (_cursor && focus is not null)
            DrawCursor(canvas, dest, focus, t, zoomStart, zoomLength);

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
    /// A mouse pointer that glides from a corner of the window to the focus area, clicks just before the camera
    /// zooms in (with a ripple in the accent color) and stays there until it fades out.
    /// </summary>
    private void DrawCursor(SKCanvas canvas, SKRect dest, FocusArea focus, float t, float zoomStart, float zoomLength)
    {
        var click = zoomStart - 0.1f;
        var appear = Math.Min(0.45f, click * 0.3f);
        var show = Progress(t, appear, 0.2f) * (1 - Progress(t, zoomStart + zoomLength + 0.5f, 0.3f));
        if (show <= 0)
            return;

        // Start in the corner farthest from the target, so the pointer travels across the window.
        var goalX = (float)(focus.X + focus.Width / 2);
        var goalY = (float)(focus.Y + focus.Height / 2);
        var startX = goalX > 0.5f ? 0.18f : 0.8f;
        var startY = goalY > 0.55f ? 0.2f : 0.74f;

        // A slight curve feels like a hand moving the mouse.
        var m = EaseInOut(Progress(t, appear, Math.Max(0.1f, click - 0.12f - appear)));
        var bendX = (startY - goalY) * 0.18f;
        var bendY = (goalX - startX) * 0.18f;
        var controlX = (startX + goalX) / 2 + bendX;
        var controlY = (startY + goalY) / 2 + bendY;
        var u = 1 - m;
        var x = u * u * startX + 2 * u * m * controlX + m * m * goalX;
        var y = u * u * startY + 2 * u * m * controlY + m * m * goalY;
        var tip = new SKPoint(dest.Left + x * dest.Width, dest.Top + y * dest.Height);

        // Click: a ring grows out of the tip and the pointer dips for a moment.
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
