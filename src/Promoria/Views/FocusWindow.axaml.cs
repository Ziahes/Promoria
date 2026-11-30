using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Promoria.Localization;
using Promoria.Models;

namespace Promoria.Views;

/// <summary>Answer of <see cref="FocusWindow"/>. A null result means the user canceled.</summary>
public sealed record FocusEditResult(IReadOnlyList<FocusArea> Areas);

/// <summary>
/// Lets the user drag up to three rectangles over a screenshot; the camera visits them in the order they were drawn.
/// Drawing one more when there are three already replaces the last one.
/// </summary>
public partial class FocusWindow : Window
{
    private const double MinimumSize = 0.03;

    private readonly Bitmap? _bitmap;
    private readonly List<Rect> _areas = [];
    private Point? _start;
    private Rect? _drawing;

    public FocusWindow() => InitializeComponent();

    public FocusWindow(string imagePath, IReadOnlyList<FocusArea> areas, UiText text) : this()
    {
        Title = text.FocusTitle;
        HelpText.Text = text.FocusHelp;
        OkButton.Content = text.FocusOk;
        ClearButton.Content = text.FocusClear;
        UndoButton.Content = text.FocusRemoveLast;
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

        _areas.AddRange(areas.Take(Scene.MaxFocusAreas).Select(a => new Rect(a.X, a.Y, a.Width, a.Height)));
        Surface.SizeChanged += (_, _) => UpdateAreas();
        Closed += (_, _) => _bitmap?.Dispose();
        UpdateAreas();
    }

    /// <summary>Where the picture is drawn inside the surface (Stretch="Uniform" centers it).</summary>
    private Rect ImageRect()
    {
        if (_bitmap is null)
            return default;

        var bounds = Surface.Bounds.Size;
        var size = _bitmap.Size;
        var scale = Math.Min(bounds.Width / size.Width, bounds.Height / size.Height);
        var width = size.Width * scale;
        var height = size.Height * scale;
        return new Rect((bounds.Width - width) / 2, (bounds.Height - height) / 2, width, height);
    }

    /// <summary>Pointer position as a fraction of the picture, kept inside it.</summary>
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

        _drawing = new Rect(start, ToImage(e.GetPosition(Surface))).Normalize();
        UpdateAreas();
    }

    private void OnPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (_start is null)
            return;

        _start = null;
        e.Pointer.Capture(null);

        // A click without dragging is not an area.
        if (_drawing is { } area && area.Width >= MinimumSize && area.Height >= MinimumSize)
        {
            if (_areas.Count == Scene.MaxFocusAreas)
                _areas.RemoveAt(_areas.Count - 1);
            _areas.Add(area);
        }

        _drawing = null;
        UpdateAreas();
    }

    /// <summary>Draws every area with its number, plus the one being dragged.</summary>
    private void UpdateAreas()
    {
        Areas.Children.Clear();
        UndoButton.IsEnabled = _areas.Count > 0;

        var rect = ImageRect();
        if (rect.Width <= 0)
            return;

        var all = _drawing is { } drawing ? _areas.Append(drawing).ToList() : _areas;
        for (var i = 0; i < all.Count; i++)
        {
            var area = all[i];
            var number = Math.Min(i + 1, Scene.MaxFocusAreas);
            var box = new Border
            {
                BorderBrush = new SolidColorBrush(Color.Parse("#A78BFA")),
                BorderThickness = new Thickness(2),
                Background = new SolidColorBrush(Color.Parse("#338B5CF6")),
                CornerRadius = new CornerRadius(4),
                Width = area.Width * rect.Width,
                Height = area.Height * rect.Height,
                Child = new Border
                {
                    Width = 26,
                    Height = 26,
                    Margin = new Thickness(6),
                    CornerRadius = new CornerRadius(13),
                    Background = new SolidColorBrush(Color.Parse("#8B5CF6")),
                    HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Top,
                    Child = new TextBlock
                    {
                        Text = number.ToString(),
                        Foreground = Brushes.White,
                        FontWeight = FontWeight.Bold,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center,
                    },
                },
            };
            Canvas.SetLeft(box, rect.X + area.X * rect.Width);
            Canvas.SetTop(box, rect.Y + area.Y * rect.Height);
            Areas.Children.Add(box);
        }
    }

    private void OnRemoveLast(object? sender, RoutedEventArgs e)
    {
        if (_areas.Count == 0)
            return;

        _areas.RemoveAt(_areas.Count - 1);
        UpdateAreas();
    }

    private void OnOk(object? sender, RoutedEventArgs e) =>
        Close(new FocusEditResult(_areas.Select(a => new FocusArea(a.X, a.Y, a.Width, a.Height)).ToList()));

    private void OnClear(object? sender, RoutedEventArgs e) => Close(new FocusEditResult([]));

    private void OnCancel(object? sender, RoutedEventArgs e) => Close(null);
}
