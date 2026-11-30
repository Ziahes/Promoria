using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using SkiaSharp;

namespace Promoria.Services;

/// <summary>
/// Draws frames at half size for the preview inside the app. Two bitmaps take turns,
/// so the Image control always gets a new source and redraws.
/// </summary>
public sealed class PreviewRenderer : IDisposable
{
    // Big enough to look sharp in the large preview, small enough to play smoothly.
    private const float Scale = 0.6f;

    // Clips are decoded smaller for the preview, so they play smoothly.
    private readonly BitmapCache _cache = new(clipWidth: 1280);
    private readonly FrameDrawer _drawer;
    private WriteableBitmap[] _buffers = [];
    private VideoFormat? _format;
    private int _next;

    public PreviewRenderer() => _drawer = new FrameDrawer(_cache);

    public Bitmap Render(VideoContent video, int sceneIndex, double time)
    {
        // New bitmaps only when the video changes shape. The old ones may still be on screen, so they are not disposed here.
        if (_format != video.Format)
        {
            _format = video.Format;
            var size = new PixelSize((int)(video.Format.Width * Scale), (int)(video.Format.Height * Scale));
            _buffers =
            [
                new WriteableBitmap(size, new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Premul),
                new WriteableBitmap(size, new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Premul),
            ];
        }

        var bitmap = _buffers[_next];
        _next ^= 1;

        using var buffer = bitmap.Lock();
        var info = new SKImageInfo(buffer.Size.Width, buffer.Size.Height, SKColorType.Bgra8888, SKAlphaType.Premul);
        using var surface = SKSurface.Create(info, buffer.Address, buffer.RowBytes);
        var canvas = surface.Canvas;
        canvas.Scale(Scale);
        _drawer.Draw(canvas, video, sceneIndex, time);
        canvas.Flush();

        return bitmap;
    }

    public void Dispose()
    {
        _cache.Dispose();
        foreach (var buffer in _buffers)
            buffer.Dispose();
    }
}
