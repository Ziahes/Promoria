using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Promoria.Localization;
using Promoria.Models;

namespace Promoria.Views;

/// <summary>Answer of <see cref="FocusWindow"/>. A null result means the user canceled.</summary>
public sealed record FocusEditResult(FocusArea? Focus);

/// <summary>Lets the user drag a rectangle over a screenshot to choose where the camera zooms.</summary>
public partial class FocusWindow : Window
{
    private const double MinimumSize = 0.03;

    private readonly Bitmap? _bitmap;
    private Point? _start;
    private Rect? _selection;

    public FocusWindow() => InitializeComponent();

    public FocusWindow(string imagePath, FocusArea? focus, UiText text) : this()
    {
        Title = text.FocusTitle;
        HelpText.Text = text.FocusHelp;
        OkButton.Content = text.FocusOk;
        ClearButton.Content = text.FocusClear;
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

        if (focus is not null)
            _selection = new Rect(focus.X, focus.Y, focus.Width, focus.Height);

        Surface.SizeChanged += (_, _) => UpdateSelection();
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

        var current = ToImage(e.GetPosition(Surface));
        _selection = new Rect(start, current).Normalize();
        UpdateSelection();
    }

    private void OnPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (_start is null)
            return;

        _start = null;
        e.Pointer.Capture(null);

        // A click without dragging is not a selection.
        if (_selection is { } selection && (selection.Width < MinimumSize || selection.Height < MinimumSize))
            _selection = null;

        UpdateSelection();
    }

    private void UpdateSelection()
    {
        var rect = ImageRect();
        if (_selection is not { } selection || rect.Width <= 0)
        {
            Selection.IsVisible = false;
            return;
        }

        Selection.IsVisible = true;
        Canvas.SetLeft(Selection, rect.X + selection.X * rect.Width);
        Canvas.SetTop(Selection, rect.Y + selection.Y * rect.Height);
        Selection.Width = selection.Width * rect.Width;
        Selection.Height = selection.Height * rect.Height;
    }

    private void OnOk(object? sender, RoutedEventArgs e) =>
        Close(new FocusEditResult(_selection is { } s ? new FocusArea(s.X, s.Y, s.Width, s.Height) : null));

    private void OnClear(object? sender, RoutedEventArgs e) => Close(new FocusEditResult(null));

    private void OnCancel(object? sender, RoutedEventArgs e) => Close(null);
}
