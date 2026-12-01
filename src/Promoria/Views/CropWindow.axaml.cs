using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Promoria.Localization;
using Promoria.Models;

namespace Promoria.Views;

/// <summary>
/// Lets the user drag the part of a screenshot to keep; everything outside is dimmed. The answer is that part as
/// a fraction of the image, or null if the user canceled.
/// </summary>
public partial class CropWindow : Window
{
    private const double MinimumSize = 0.1;

    private readonly Bitmap? _bitmap;
    private Point? _start;
    private Rect? _area;

    public CropWindow() => InitializeComponent();

    public CropWindow(string imagePath, UiText text) : this()
    {
        Title = text.CropTitle;
        HelpText.Text = text.CropHelp;
        OkButton.Content = text.CropOk;
        CancelButton.Content = text.Cancel;

        try
        {
            _bitmap = new Bitmap(imagePath);
            Picture.Source = _bitmap;
        }
        catch
        {
            // A broken image just shows nothing; the user can still cancel.
        }

        Surface.SizeChanged += (_, _) => UpdateOverlay();
        Closed += (_, _) => _bitmap?.Dispose();
    }

    /// <summary>Where the picture is drawn inside the surface (Stretch="Uniform" centers it).</summary>
    private Rect ImageRect()
    {
        if (_bitmap is null)
            return default;

        var bounds = Surface.Bounds.Size;
        var size = _bitmap.Size;
        var scale = Math.Min(bounds.Width / size.Width, bounds.Height / size.Height);
        return new Rect((bounds.Width - size.Width * scale) / 2, (bounds.Height - size.Height * scale) / 2,
            size.Width * scale, size.Height * scale);
    }

    private Point ToImage(Point point)
    {
        var rect = ImageRect();
        if (rect.Width <= 0 || rect.Height <= 0)
            return default;

        return new Point(
            Math.Clamp((point.X - rect.X) / rect.Width, 0, 1),
            Math.Clamp((point.Y - rect.Y) / rect.Height, 0, 1));
    }

    private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (_bitmap is null)
            return;

        _start = ToImage(e.GetPosition(Surface));
        e.Pointer.Capture(Surface);
    }

    private void OnPointerMoved(object? sender, PointerEventArgs e)
    {
        if (_start is not { } start)
            return;

        _area = new Rect(start, ToImage(e.GetPosition(Surface))).Normalize();
        UpdateOverlay();
    }

    private void OnPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        _start = null;
        e.Pointer.Capture(null);
        UpdateOverlay();
    }

    /// <summary>Dims the parts that will be cut off and outlines the part that stays.</summary>
    private void UpdateOverlay()
    {
        Overlay.Children.Clear();
        var valid = _area is { Width: >= MinimumSize, Height: >= MinimumSize };
        OkButton.IsEnabled = valid;

        var image = ImageRect();
        if (_area is not { } area || image.Width <= 0)
            return;

        var keep = new Rect(image.X + area.X * image.Width, image.Y + area.Y * image.Height,
            area.Width * image.Width, area.Height * image.Height);
        var shade = new SolidColorBrush(Color.Parse("#B0000000"));
        Rect[] outside =
        [
            new(image.X, image.Y, image.Width, keep.Y - image.Y),
            new(image.X, keep.Bottom, image.Width, image.Bottom - keep.Bottom),
            new(image.X, keep.Y, keep.X - image.X, keep.Height),
            new(keep.Right, keep.Y, image.Right - keep.Right, keep.Height),
        ];
        foreach (var part in outside.Where(r => r.Width > 0 && r.Height > 0))
            Add(new Rectangle { Width = part.Width, Height = part.Height, Fill = shade }, part.X, part.Y);

        Add(new Rectangle
        {
            Width = keep.Width,
            Height = keep.Height,
            Stroke = new SolidColorBrush(Color.Parse(valid ? "#A78BFA" : "#F472B6")),
            StrokeThickness = 2,
        }, keep.X, keep.Y);
    }

    private void Add(Control control, double x, double y)
    {
        Canvas.SetLeft(control, x);
        Canvas.SetTop(control, y);
        Overlay.Children.Add(control);
    }

    private void OnOk(object? sender, RoutedEventArgs e)
    {
        if (_area is { } area)
            Close(new FocusArea(area.X, area.Y, area.Width, area.Height));
    }

    private void OnCancel(object? sender, RoutedEventArgs e) => Close(null);
}
