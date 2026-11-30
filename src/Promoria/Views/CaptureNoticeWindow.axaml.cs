using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Promoria.Localization;

namespace Promoria.Views;

/// <summary>
/// Small card in the corner while capture mode is on. It never takes the focus from the app being captured.
/// </summary>
public partial class CaptureNoticeWindow : Window
{
    private readonly UiText? _text;

    public event Action? StopRequested;

    public CaptureNoticeWindow() => InitializeComponent();

    public CaptureNoticeWindow(UiText text) : this()
    {
        _text = text;
        TitleText.Text = text.CaptureModeTitle;
        DetailText.Text = text.CaptureModeHint;
        StopButton.Content = text.StopCapture;
        Opened += (_, _) => MoveToCorner();
    }

    public void ShowCaptured(int count)
    {
        if (_text is not null)
            DetailText.Text = string.Format(_text.CapturedFormat, count);
    }

    public void ShowFailed()
    {
        if (_text is not null)
            DetailText.Text = _text.CaptureFailed;
    }

    private void MoveToCorner()
    {
        var screen = Screens.Primary ?? Screens.All.FirstOrDefault();
        if (screen is null)
            return;

        var area = screen.WorkingArea;
        var margin = (int)(16 * screen.Scaling);
        Position = new PixelPoint(
            area.Right - (int)(Bounds.Width * screen.Scaling) - margin,
            area.Bottom - (int)(Bounds.Height * screen.Scaling) - margin);
    }

    private void OnStop(object? sender, RoutedEventArgs e) => StopRequested?.Invoke();
}
