using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Promoria.Models;
using Promoria.ViewModels;

namespace Promoria.Views;

public partial class MainWindow : Window
{
    private const string SceneFormat = "promoria-scene";

    private static readonly string[] ImageExtensions = [".png", ".jpg", ".jpeg", ".webp", ".bmp"];

    private bool _closeConfirmed;

    public MainWindow()
    {
        InitializeComponent();

        DragDrop.SetAllowDrop(this, true);
        AddHandler(DragDrop.DragOverEvent, OnDragOver);
        AddHandler(DragDrop.DropEvent, OnDrop);
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);

        if (DataContext is MainWindowViewModel viewModel)
            viewModel.AskSaveChanges = async () =>
                await new UnsavedWindow(viewModel.Text).ShowDialog<UnsavedChoice?>(this) ?? UnsavedChoice.Cancel;
    }

    protected override async void OnClosing(WindowClosingEventArgs e)
    {
        base.OnClosing(e);

        if (_closeConfirmed || DataContext is not MainWindowViewModel { IsDirty: true } viewModel)
            return;

        // Keep the window open while the user decides; close it again afterwards if they agree.
        e.Cancel = true;
        if (await viewModel.ConfirmDiscardAsync())
        {
            _closeConfirmed = true;
            Close();
        }
    }

    // ── Drag and drop ──────────────────────────────────────────────────────

    /// <summary>Starts dragging a scene by its handle, to drop it on another scene.</summary>
    private async void OnSceneDragStart(object? sender, PointerPressedEventArgs e)
    {
        if ((sender as Control)?.DataContext is not Scene scene)
            return;

        var data = new DataObject();
        data.Set(SceneFormat, scene);
        await DragDrop.DoDragDrop(e, data, DragDropEffects.Move);
    }

    private void OnDragOver(object? sender, DragEventArgs e)
    {
        e.DragEffects = e.Data.Contains(SceneFormat) ? DragDropEffects.Move
            : e.Data.Contains(DataFormats.Files) ? DragDropEffects.Copy
            : DragDropEffects.None;
    }

    /// <summary>A scene dropped on another moves there; dropped images become scenes; a .promoria file opens.</summary>
    private async void OnDrop(object? sender, DragEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel)
            return;

        if (e.Data.Get(SceneFormat) is Scene dragged)
        {
            if ((e.Source as Control)?.DataContext is Scene target)
                viewModel.MoveScene(dragged, target);
            return;
        }

        var paths = e.Data.GetFiles()?.Select(f => f.TryGetLocalPath()).OfType<string>().ToList() ?? [];

        if (paths.FirstOrDefault(p => p.EndsWith(".promoria", StringComparison.OrdinalIgnoreCase)) is { } project)
        {
            await viewModel.OpenProjectFile(project);
            return;
        }

        foreach (var path in paths.Where(p => ImageExtensions.Contains(Path.GetExtension(p).ToLowerInvariant())))
            viewModel.AddImage(path);
    }

    // ── Scenes ─────────────────────────────────────────────────────────────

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
