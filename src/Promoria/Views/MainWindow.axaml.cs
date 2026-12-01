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
        {
            viewModel.AskSaveChanges = async () =>
                await new UnsavedWindow(viewModel.Text).ShowDialog<UnsavedChoice?>(this) ?? UnsavedChoice.Cancel;
            viewModel.ConfirmReview = async issues =>
                await new ReviewWindow(issues, viewModel.Text).ShowDialog<bool?>(this) ?? false;
        }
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
        // Closing Promoria also ends capture mode; a clip being recorded is finished.
        _ = _recorder?.StopAsync();
        _hotkey?.Dispose();
        _clipHotkey?.Dispose();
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

        foreach (var path in paths.Where(p => ImageExtensions.Contains(Path.GetExtension(p).ToLowerInvariant()) || VideoClips.IsVideo(p)))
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
    private HotkeyListener? _clipHotkey;
    private CaptureNoticeWindow? _notice;
    private ClipRecorder? _recorder;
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

        // Ctrl+Alt+R records a clip of the window in front; if another app uses it, screenshots still work.
        var clipHotkey = new HotkeyListener(HotkeyListener.Control | HotkeyListener.Alt, 'R');
        if (await clipHotkey.Registered)
        {
            _clipHotkey = clipHotkey;
            _clipHotkey.Pressed += () => Dispatcher.UIThread.Post(() => _ = ToggleRecording(viewModel));
        }
        else
        {
            clipHotkey.Dispose();
        }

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

    /// <summary>The first press starts recording the window in front; the next one stops and adds the clip.</summary>
    private async Task ToggleRecording(MainWindowViewModel viewModel)
    {
        if (_recorder is not null)
        {
            await FinishRecording(viewModel);
            return;
        }

        if (WindowCapture.ForegroundWindow() is not { } window)
            return;

        try
        {
            var recorder = ClipRecorder.Start(window);
            _recorder = recorder;
            _notice?.ShowRecording();

            // At the time limit FFmpeg stops by itself: the clip is added the same way.
            _ = recorder.Completed.ContinueWith(_ => Dispatcher.UIThread.Post(() =>
            {
                if (_recorder == recorder)
                    _ = FinishRecording(viewModel);
            }));
        }
        catch
        {
            _notice?.ShowFailed();
        }
    }

    private async Task FinishRecording(MainWindowViewModel viewModel)
    {
        if (_recorder is not { } recorder)
            return;

        _recorder = null;
        var path = await recorder.StopAsync();
        if (File.Exists(path) && new FileInfo(path).Length > 0)
        {
            viewModel.AddImage(path);
            _notice?.ShowCaptured(++_captured);
        }
        else
        {
            _notice?.ShowFailed();
        }
    }

    private async void StopCaptureMode(MainWindowViewModel viewModel)
    {
        if (_hotkey is null)
            return;

        await FinishRecording(viewModel);
        _hotkey.Dispose();
        _hotkey = null;
        _clipHotkey?.Dispose();
        _clipHotkey = null;
        _notice?.Close();
        _notice = null;

        WindowState = WindowState.Normal;
        Activate();
        viewModel.Status = string.Format(viewModel.Text.CaptureModeDoneFormat, _captured);
    }

    private async void OnCropSelected(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel { SelectedScene: { CanCrop: true, ImagePath: { } path } scene } viewModel)
            return;

        if (await new CropWindow(path, viewModel.Text).ShowDialog<FocusArea?>(this) is { } keep)
            viewModel.CropScene(scene, keep);
    }

    private async void OnEditSelectedFocus(object? sender, RoutedEventArgs e)
    {
        // For a clip, the areas are drawn on a still from its start.
        if (DataContext is not MainWindowViewModel { SelectedScene: { StillPath: { } path } scene } viewModel)
            return;

        var result = await new FocusWindow(path, scene.FocusAreas, viewModel.Text).ShowDialog<FocusEditResult?>(this);
        if (result is null)
            return;

        scene.FocusAreas = [.. result.Areas];

        // Each extra area needs time for the camera to travel there and stay a moment.
        var minimum = 2.5m + 1.8m * (result.Areas.Count - 1);
        if (result.Areas.Count > 1 && scene.Duration < minimum)
            scene.Duration = minimum;
    }
}
