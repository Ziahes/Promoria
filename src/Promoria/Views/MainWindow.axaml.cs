using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Promoria.Services;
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

    protected override void OnClosed(EventArgs e)
    {
        // Closing Promoria also ends capture mode.
        _hotkey?.Dispose();
        _notice?.Close();
        base.OnClosed(e);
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

    private void Select(object? sender)
    {
        if ((sender as Control)?.DataContext is Scene scene && DataContext is MainWindowViewModel viewModel)
            viewModel.SelectedScene = scene;
    }

    private async void OnCaptureWindow(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel)
            return;

        var dialog = new CaptureWindow(viewModel.Text);
        var path = await dialog.ShowDialog<string?>(this);
        if (path is not null)
            viewModel.AddImage(path);
        else if (dialog.CaptureModeRequested)
            await StartCaptureMode(viewModel);
    }

    // ── Capture mode ───────────────────────────────────────────────────────

    private HotkeyListener? _hotkey;
    private CaptureNoticeWindow? _notice;
    private int _captured;

    /// <summary>Promoria steps aside; every Ctrl+Alt+P captures the window in front and adds it as a scene.</summary>
    private async Task StartCaptureMode(MainWindowViewModel viewModel)
    {
        var hotkey = new HotkeyListener(HotkeyListener.Control | HotkeyListener.Alt, 'P');
        if (!await hotkey.Registered)
        {
            hotkey.Dispose();
            viewModel.Status = viewModel.Text.HotkeyBusy;
            return;
        }

        _hotkey = hotkey;
        _hotkey.Pressed += () => Dispatcher.UIThread.Post(() => _ = CaptureActiveWindow(viewModel));
        _captured = 0;

        _notice = new CaptureNoticeWindow(viewModel.Text);
        _notice.StopRequested += () => StopCaptureMode(viewModel);
        _notice.Show();
        WindowState = WindowState.Minimized;
    }

    private async Task CaptureActiveWindow(MainWindowViewModel viewModel)
    {
        // Promoria's own windows (the notice) are skipped: they are not what the user wants in the video.
        if (WindowCapture.ForegroundWindow() is not { } window)
            return;

        try
        {
            viewModel.AddImage(await WindowCapture.CaptureAsync(window));
            _notice?.ShowCaptured(++_captured);
        }
        catch
        {
            _notice?.ShowFailed();
        }
    }

    private void StopCaptureMode(MainWindowViewModel viewModel)
    {
        if (_hotkey is null)
            return;

        _hotkey.Dispose();
        _hotkey = null;
        _notice?.Close();
        _notice = null;

        WindowState = WindowState.Normal;
        Activate();
        viewModel.Status = string.Format(viewModel.Text.CaptureModeDoneFormat, _captured);
    }

    private async void OnEditSelectedFocus(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel { SelectedScene: { ImagePath: { } path } scene } viewModel)
            return;

        var result = await new FocusWindow(path, scene.Focus, viewModel.Text).ShowDialog<FocusEditResult?>(this);
        if (result is not null)
            scene.Focus = result.Focus;
    }
}
