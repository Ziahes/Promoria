using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Promoria.Models;
using Promoria.ViewModels;

namespace Promoria.Views;

public partial class MainWindow : Window
{
    public MainWindow() => InitializeComponent();

    private void OnScenePointerPressed(object? sender, PointerPressedEventArgs e) => Select(sender);

    // Clicking into a scene's text box also selects that scene.
    private void OnSceneGotFocus(object? sender, GotFocusEventArgs e) => Select(sender);

    private void Select(object? sender)
    {
        if ((sender as Control)?.DataContext is Scene scene && DataContext is MainWindowViewModel viewModel)
            viewModel.SelectedScene = scene;
    }

    private async void OnOpenSettings(object? sender, RoutedEventArgs e) =>
        await new SettingsWindow { DataContext = DataContext }.ShowDialog(this);

    private async void OnCaptureWindow(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel)
            return;

        var path = await new CaptureWindow(viewModel.Text).ShowDialog<string?>(this);
        if (path is not null)
            viewModel.AddImage(path);
    }

    private async void OnEditFocus(object? sender, RoutedEventArgs e)
    {
        if ((sender as Control)?.DataContext is not Scene { ImagePath: { } path } scene
            || DataContext is not MainWindowViewModel viewModel)
            return;

        viewModel.SelectedScene = scene;
        var result = await new FocusWindow(path, scene.Focus, viewModel.Text).ShowDialog<FocusEditResult?>(this);
        if (result is not null)
            scene.Focus = result.Focus;
    }
}
