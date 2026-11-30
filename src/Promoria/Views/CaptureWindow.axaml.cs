using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Promoria.Localization;
using Promoria.Services;

namespace Promoria.Views;

/// <summary>Lists the open windows; the chosen one is captured and its PNG path returned.</summary>
public partial class CaptureWindow : Window
{
    private readonly UiText? _text;

    public CaptureWindow() => InitializeComponent();

    /// <summary>True when the user chose capture mode instead of a single window.</summary>
    public bool CaptureModeRequested { get; private set; }

    public CaptureWindow(UiText text) : this()
    {
        _text = text;
        Title = text.CaptureWindow;
        HelpText.Text = string.Format(text.CaptureHelpFormat, WindowCapture.CaptureFolder);
        RefreshButton.Content = text.Refresh;
        CancelButton.Content = text.Cancel;
        CaptureButton.Content = text.Capture;
        CaptureModeButton.Content = text.StartCaptureMode;
        LoadWindows();
    }

    private void LoadWindows()
    {
        WindowList.ItemsSource = WindowCapture.ListWindows();
        WindowList.SelectedIndex = 0;
    }

    private void OnCaptureMode(object? sender, RoutedEventArgs e)
    {
        CaptureModeRequested = true;
        Close(null);
    }

    private void OnRefresh(object? sender, RoutedEventArgs e) => LoadWindows();

    private void OnCancel(object? sender, RoutedEventArgs e) => Close(null);

    private void OnListDoubleTapped(object? sender, TappedEventArgs e) => OnCapture(sender, e);

    private async void OnCapture(object? sender, RoutedEventArgs e)
    {
        if (WindowList.SelectedItem is not CapturableWindow window)
            return;

        CaptureButton.IsEnabled = false;
        try
        {
            Close(await WindowCapture.CaptureAsync(window));
        }
        catch
        {
            ErrorText.Text = _text?.CaptureFailed;
            CaptureButton.IsEnabled = true;
        }
    }
}
