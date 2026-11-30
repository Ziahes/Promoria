using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.Reflection;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Promoria.Localization;
using Promoria.Models;
using Promoria.Services;

namespace Promoria.ViewModels;

public enum UnsavedChoice { Save, DontSave, Cancel }

public sealed partial class MainWindowViewModel : ObservableObject
{
    private readonly IStorageProvider _storage;
    private readonly AppSettings _settings = SettingsStore.Load();
    private readonly PreviewRenderer _preview = new();
    private readonly DispatcherTimer _playTimer = new() { Interval = TimeSpan.FromMilliseconds(33) };
    private readonly Stopwatch _playClock = new();
    private readonly ScriptWriter _writer = new();
    private VideoContent? _playing;
    private CancellationTokenSource? _busyCancel;

    public MainWindowViewModel(IStorageProvider storage)
    {
        _storage = storage;
        _playTimer.Tick += (_, _) => OnPlayTick();
        Text = UiText.FromCode(_settings.Language);
        AttachProject(Project);
        _ = CheckForUpdates(silent: true);
    }

    public IReadOnlyList<UiText> Languages => UiText.All;

    /// <summary>A choice in a list: the id stored in the project and the name shown.</summary>
    public sealed record Option(string Id, string Name)
    {
        public override string ToString() => Name;
    }

    public IReadOnlyList<Option> Formats =>
    [
        new(VideoFormat.Vertical.Id, Text.FormatVertical),
        new(VideoFormat.Square.Id, Text.FormatSquare),
        new(VideoFormat.Wide.Id, Text.FormatWide),
    ];

    public Option SelectedFormat
    {
        get => Formats.FirstOrDefault(o => o.Id == Project.Format) ?? Formats[0];
        set
        {
            if (value is null || value.Id == Project.Format)
                return;
            Project.Format = value.Id;
            OnPropertyChanged();
        }
    }

    public IReadOnlyList<Option> Styles =>
    [
        new(VideoStyles.Modern, Text.StyleModern),
        new(VideoStyles.Minimal, Text.StyleMinimal),
        new(VideoStyles.Neon, Text.StyleNeon),
        new(VideoStyles.Gradient, Text.StyleGradient),
    ];

    public Option SelectedStyle
    {
        get => Styles.FirstOrDefault(o => o.Id == Project.Style) ?? Styles[0];
        set
        {
            if (value is null || value.Id == Project.Style)
                return;
            Project.Style = value.Id;
            OnPropertyChanged();
        }
    }

    public IReadOnlyList<Option> TransitionOptions =>
    [
        new(Transitions.Fade, Text.TransitionFade),
        new(Transitions.Slide, Text.TransitionSlide),
        new(Transitions.Zoom, Text.TransitionZoom),
        new(Transitions.Cut, Text.TransitionCut),
    ];

    public Option SelectedTransition
    {
        get => TransitionOptions.FirstOrDefault(o => o.Id == Project.Transition) ?? TransitionOptions[0];
        set
        {
            if (value is null || value.Id == Project.Transition)
                return;
            Project.Transition = value.Id;
            OnPropertyChanged();
        }
    }

    [ObservableProperty]
    private UiText _text = UiText.English;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Title))]
    private PromoProject _project = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Title))]
    private string? _projectPath;

    /// <summary>True when the project has changes that are not saved yet.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Title))]
    private bool _isDirty;

    /// <summary>Asks the user what to do with unsaved changes. Set by the window.</summary>
    public Func<Task<UnsavedChoice>>? AskSaveChanges { get; set; }

    [ObservableProperty]
    private Scene? _selectedScene;

    [ObservableProperty]
    private Bitmap? _previewImage;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PlayLabel))]
    private bool _isPreviewPlaying;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsIdle))]
    private bool _isBusy;

    [ObservableProperty]
    private double _busyProgress;

    [ObservableProperty]
    private bool _isBusyIndeterminate;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanGenerate), nameof(ShowModelDownload), nameof(AiStatusText))]
    private bool _isModelReady = ScriptWriter.IsModelReady;

    [ObservableProperty]
    private string _status = "";

    [ObservableProperty]
    private string? _lastVideoPath;

    public bool IsIdle => !IsBusy;

    public string Title => (IsDirty ? "• " : "")
        + (ProjectPath is null ? "Promoria" : $"{Path.GetFileNameWithoutExtension(ProjectPath)} — Promoria");

    public bool HasScenes => Project.Scenes.Count > 0;

    public string Summary => string.Format(Text.SummaryFormat, Project.Scenes.Count, Project.Scenes.Sum(s => (double)s.Duration));

    public string PlayLabel => IsPreviewPlaying ? Text.Stop : Text.Play;

    // ── AI settings ────────────────────────────────────────────────────────

    public IReadOnlyList<AiProvider> Providers => AiProvider.All;

    public AiProvider SelectedProvider
    {
        get => AiProvider.FromId(_settings.AiProvider);
        set
        {
            if (value is null || value.Id == SelectedProvider.Id)
                return;
            _settings.AiProvider = value.Id;
            SettingsStore.Save(_settings);
            OnAiSettingsChanged();
        }
    }

    /// <summary>API key of the selected cloud service, decrypted only while it is shown or used.</summary>
    public string ApiKey
    {
        get => SettingsStore.Unprotect(_settings.ApiKeys.GetValueOrDefault(SelectedProvider.Id));
        set
        {
            var key = value?.Trim() ?? "";
            if (key.Length == 0)
                _settings.ApiKeys.Remove(SelectedProvider.Id);
            else
                _settings.ApiKeys[SelectedProvider.Id] = SettingsStore.Protect(key);
            SettingsStore.Save(_settings);
            OnPropertyChanged(nameof(CanGenerate));
            OnPropertyChanged(nameof(AiStatusText));
        }
    }

    public string ApiModel
    {
        get => _settings.ApiModels.GetValueOrDefault(SelectedProvider.Id) ?? "";
        set
        {
            var model = value?.Trim() ?? "";
            if (model.Length == 0)
                _settings.ApiModels.Remove(SelectedProvider.Id);
            else
                _settings.ApiModels[SelectedProvider.Id] = model;
            SettingsStore.Save(_settings);
        }
    }

    public bool IsCloudProvider => SelectedProvider.IsCloud;

    public bool CanGenerate => IsCloudProvider ? ApiKey.Length > 0 : IsModelReady;

    public bool ShowModelDownload => !IsCloudProvider && !IsModelReady;

    public string AiStatusText => IsCloudProvider
        ? string.Format(ApiKey.Length > 0 ? Text.UsingCloudFormat : Text.NeedApiKey, SelectedProvider.Name)
        : IsModelReady ? Text.ModelReady : Text.ModelMissing;

    public string ProviderNote => IsCloudProvider ? string.Format(Text.CloudNoteFormat, SelectedProvider.Name) : Text.LocalNote;

    private void OnAiSettingsChanged()
    {
        foreach (var name in new[] { nameof(SelectedProvider), nameof(ApiKey), nameof(ApiModel), nameof(IsCloudProvider),
                     nameof(CanGenerate), nameof(ShowModelDownload), nameof(AiStatusText), nameof(ProviderNote) })
            OnPropertyChanged(name);
    }

    [RelayCommand]
    private void OpenKeyPage()
    {
        if (SelectedProvider.KeyPage.Length > 0)
            Process.Start(new ProcessStartInfo(SelectedProvider.KeyPage) { UseShellExecute = true });
    }

    /// <summary>Language the AI writes in. Stored in the project as a code.</summary>
    public UiText VideoLanguage
    {
        get => UiText.FromCode(Project.VideoLanguage);
        set
        {
            if (value is null || value.Code == Project.VideoLanguage)
                return;
            Project.VideoLanguage = value.Code;
            OnPropertyChanged();
        }
    }

    partial void OnTextChanged(UiText value)
    {
        _settings.Language = value.Code;
        SettingsStore.Save(_settings);
        OnPropertyChanged(nameof(Summary));
        OnPropertyChanged(nameof(PlayLabel));
        OnPropertyChanged(nameof(AiStatusText));
        OnPropertyChanged(nameof(ProviderNote));
        foreach (var name in new[] { nameof(Formats), nameof(SelectedFormat), nameof(Styles), nameof(SelectedStyle),
                     nameof(TransitionOptions), nameof(SelectedTransition), nameof(UpdateButtonText) })
            OnPropertyChanged(name);
    }

    partial void OnProjectChanged(PromoProject? oldValue, PromoProject newValue)
    {
        StopPreview();
        if (oldValue is not null)
            DetachProject(oldValue);
        AttachProject(newValue);
        SelectedScene = newValue.Scenes.FirstOrDefault();
        OnPropertyChanged(nameof(VideoLanguage));
        OnPropertyChanged(nameof(SelectedFormat));
        OnPropertyChanged(nameof(SelectedStyle));
        OnPropertyChanged(nameof(SelectedTransition));
    }

    partial void OnSelectedSceneChanged(Scene? oldValue, Scene? newValue)
    {
        if (oldValue is not null)
            oldValue.IsSelected = false;
        if (newValue is not null)
            newValue.IsSelected = true;

        StopPreview();
        RefreshPreview();
    }

    // ── Updates ────────────────────────────────────────────────────────────

    private static readonly HttpClient UpdateHttp = new() { Timeout = TimeSpan.FromMinutes(10) };

    private static Version CurrentVersion => Assembly.GetEntryAssembly()?.GetName().Version ?? new Version(0, 0, 0);

    /// <summary>Asks the app to close so the downloaded update can install. Set by App.</summary>
    public event Action? ShutdownRequested;

    public string VersionText => $"Promoria v{CurrentVersion.ToString(3)}";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(UpdateAvailable), nameof(UpdateButtonText))]
    private UpdateInfo? _update;

    [ObservableProperty]
    private string _updateStatus = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanCheckUpdates))]
    private bool _isUpdating;

    [ObservableProperty]
    private double _updateProgress;

    public bool UpdateAvailable => Update is { IsNewer: true };

    public bool CanCheckUpdates => !IsUpdating;

    public string UpdateButtonText => string.Format(Text.UpdateToFormat, Update?.LatestTag);

    [RelayCommand]
    private Task CheckUpdates() => CheckForUpdates(silent: false);

    /// <summary>Looks for a newer release. Silent on startup: only a found update is shown.</summary>
    private async Task CheckForUpdates(bool silent)
    {
        if (!silent)
            UpdateStatus = Text.CheckingUpdates;

        try
        {
            Update = await UpdateChecker.CheckAsync(UpdateHttp, CurrentVersion);
            if (UpdateAvailable)
                UpdateStatus = string.Format(Text.UpdateAvailableFormat, Update!.LatestTag);
            else if (!silent)
                UpdateStatus = Text.UpToDate;
        }
        catch
        {
            if (!silent)
                UpdateStatus = Text.UpdateCheckFailed;
        }
    }

    /// <summary>
    /// Downloads the installer or the portable zip, depending on how Promoria is installed, starts it and closes
    /// Promoria. When this copy cannot update itself (a development build), opens the release page instead.
    /// </summary>
    [RelayCommand]
    private async Task InstallUpdate()
    {
        if (Update is not { IsNewer: true } update)
            return;

        var kind = AppUpdater.DetectInstallKind();
        if (AppUpdater.AssetFor(update, kind) is not { } asset)
        {
            Process.Start(new ProcessStartInfo(update.ReleaseUrl) { UseShellExecute = true });
            return;
        }

        if (!await ConfirmDiscardAsync())
            return;

        IsUpdating = true;
        UpdateProgress = 0;
        var progress = new Progress<double>(value =>
        {
            if (!IsUpdating)
                return;
            UpdateProgress = value * 100;
            UpdateStatus = string.Format(Text.DownloadingUpdateFormat, value * 100);
        });

        try
        {
            var path = AppUpdater.DownloadPathFor(asset);
            await AppUpdater.DownloadAsync(UpdateHttp, asset, path, progress, CancellationToken.None);
            AppUpdater.Launch(path, kind);

            // The user already chose what to do with unsaved changes.
            IsDirty = false;
            ShutdownRequested?.Invoke();
        }
        catch (Exception ex)
        {
            UpdateStatus = string.Format(Text.UpdateFailedFormat, ex.Message);
        }
        finally
        {
            IsUpdating = false;
        }
    }

    [RelayCommand]
    private void OpenReleases() =>
        Process.Start(new ProcessStartInfo(UpdateChecker.ReleasesUrl) { UseShellExecute = true });

    // ── Project ────────────────────────────────────────────────────────────

    [RelayCommand]
    private async Task NewProject()
    {
        if (!await ConfirmDiscardAsync())
            return;

        Project = new PromoProject();
        ProjectPath = null;
        IsDirty = false;
        Status = "";
        LastVideoPath = null;
    }

    /// <summary>
    /// Before replacing or closing the project: true if it is fine to go on (nothing unsaved, saved now,
    /// or the user chose not to save), false if the user canceled.
    /// </summary>
    public async Task<bool> ConfirmDiscardAsync()
    {
        if (!IsDirty || AskSaveChanges is null)
            return true;

        switch (await AskSaveChanges())
        {
            case UnsavedChoice.Save:
                await SaveProject();
                return !IsDirty; // still dirty if the user canceled the save dialog
            case UnsavedChoice.DontSave:
                return true;
            default:
                return false;
        }
    }

    /// <summary>Opens a project from a path, for example one dropped on the window.</summary>
    public async Task OpenProjectFile(string path)
    {
        if (!await ConfirmDiscardAsync())
            return;

        try
        {
            Project = PromoProject.Load(path);
            ProjectPath = path;
            IsDirty = false;
            Status = "";
            LastVideoPath = null;
        }
        catch (Exception ex)
        {
            Status = string.Format(Text.OpenFailedFormat, ex.Message);
        }
    }

    [RelayCommand]
    private async Task OpenProject()
    {
        if (!await ConfirmDiscardAsync())
            return;

        var files = await _storage.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            FileTypeFilter = [ProjectFileType()],
        });

        if (files.Count > 0 && files[0].TryGetLocalPath() is { } path)
        {
            IsDirty = false; // already confirmed above
            await OpenProjectFile(path);
        }
    }

    [RelayCommand]
    private async Task SaveProject()
    {
        var path = ProjectPath;
        if (path is null)
        {
            var file = await _storage.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                SuggestedFileName = string.IsNullOrWhiteSpace(Project.AppName) ? "Promo" : Project.AppName.Trim(),
                DefaultExtension = PromoProject.FileExtension,
                FileTypeChoices = [ProjectFileType()],
            });
            path = file?.TryGetLocalPath();
            if (path is null)
                return;
        }

        try
        {
            Project.Save(path);
            ProjectPath = path;
            IsDirty = false;
            Status = string.Format(Text.SavedFormat, Path.GetFileName(path));
        }
        catch (Exception ex)
        {
            Status = ex.Message;
        }
    }

    [RelayCommand]
    private async Task ChooseLogo()
    {
        if (await PickImages(allowMultiple: false) is not [var path])
            return;

        Project.LogoPath = path;
        if (ColorExtractor.FromImage(path) is { } color)
            Project.AccentColor = color;
    }

    [RelayCommand]
    private async Task ChooseMusic()
    {
        var files = await _storage.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            FileTypeFilter = [new FilePickerFileType(Text.AudioFileType) { Patterns = ["*.mp3", "*.wav", "*.ogg", "*.m4a", "*.flac"] }],
        });

        if (files.Count > 0 && files[0].TryGetLocalPath() is { } path)
            Project.MusicPath = path;
    }

    [RelayCommand]
    private void RemoveMusic() => Project.MusicPath = null;

    // ── Scenes ─────────────────────────────────────────────────────────────

    [RelayCommand]
    private async Task AddImages()
    {
        Scene? first = null;
        foreach (var path in await PickImages(allowMultiple: true))
        {
            var scene = new Scene { ImagePath = path };
            Project.Scenes.Add(scene);
            first ??= scene;
        }

        if (first is not null)
            SelectedScene = first;
    }

    public bool CanCaptureWindows => WindowCapture.IsSupported;

    /// <summary>Adds a scene for an image that already exists, such as a window capture.</summary>
    public void AddImage(string path)
    {
        var scene = new Scene { ImagePath = path };
        Project.Scenes.Add(scene);
        SelectedScene = scene;
    }

    [RelayCommand]
    private void AddOutro()
    {
        var outro = Project.Scenes.FirstOrDefault(s => s.IsOutro);
        if (outro is null)
        {
            outro = new Scene { IsOutro = true };
            Project.Scenes.Add(outro);
        }

        SelectedScene = outro;
    }

    [RelayCommand]
    private void AddTextScene()
    {
        var scene = new Scene();
        Project.Scenes.Add(scene);
        SelectedScene = scene;
    }

    [RelayCommand]
    private async Task ChooseSceneImage(Scene scene)
    {
        if (await PickImages(allowMultiple: false) is not [var path])
            return;

        // The old focus area belonged to the old screenshot.
        scene.Focus = null;
        scene.ImagePath = path;
        SelectedScene = scene;
    }

    [RelayCommand]
    private void MoveSceneUp(Scene scene)
    {
        var index = Project.Scenes.IndexOf(scene);
        if (index > 0)
            Project.Scenes.Move(index, index - 1);
    }

    [RelayCommand]
    private void MoveSceneDown(Scene scene)
    {
        var index = Project.Scenes.IndexOf(scene);
        if (index >= 0 && index < Project.Scenes.Count - 1)
            Project.Scenes.Move(index, index + 1);
    }

    /// <summary>Moves a scene to where another one is, for drag and drop in the list.</summary>
    public void MoveScene(Scene scene, Scene target)
    {
        var from = Project.Scenes.IndexOf(scene);
        var to = Project.Scenes.IndexOf(target);
        if (from >= 0 && to >= 0 && from != to)
            Project.Scenes.Move(from, to);
        SelectedScene = scene;
    }

    [RelayCommand]
    private void RemoveScene(Scene scene)
    {
        var index = Project.Scenes.IndexOf(scene);
        Project.Scenes.Remove(scene);
        if (SelectedScene == scene)
            SelectedScene = Project.Scenes.Count == 0 ? null : Project.Scenes[Math.Min(index, Project.Scenes.Count - 1)];
    }

    // ── Preview ────────────────────────────────────────────────────────────

    [RelayCommand]
    private void TogglePreview()
    {
        if (IsPreviewPlaying)
        {
            StopPreview();
            RefreshPreview();
            return;
        }

        if (!HasScenes)
            return;

        _playing = VideoContent.From(Project);
        _playClock.Restart();
        IsPreviewPlaying = true;
        _playTimer.Start();
        OnPlayTick();
    }

    private void OnPlayTick()
    {
        if (_playing is null)
            return;

        var time = _playClock.Elapsed.TotalSeconds;
        if (time >= _playing.TotalSeconds)
        {
            StopPreview();
            RefreshPreview();
            return;
        }

        var index = 0;
        while (index < _playing.Scenes.Count - 1 && time >= _playing.Scenes[index].Duration)
        {
            time -= _playing.Scenes[index].Duration;
            index++;
        }

        PreviewImage = _preview.Render(_playing, index, time);
    }

    private void StopPreview()
    {
        _playTimer.Stop();
        _playClock.Reset();
        _playing = null;
        IsPreviewPlaying = false;
    }

    /// <summary>Shows the selected scene as it looks once the camera has settled.</summary>
    private void RefreshPreview()
    {
        if (IsPreviewPlaying)
            return;

        var video = VideoContent.From(Project);
        var index = SelectedScene is null ? -1 : Project.Scenes.IndexOf(SelectedScene);
        var time = index >= 0 ? Math.Max(0, video.Scenes[index].Duration - 0.35) : 0;
        PreviewImage = _preview.Render(video, index, time);
    }

    // ── AI ─────────────────────────────────────────────────────────────────

    [RelayCommand]
    private async Task DownloadModel()
    {
        _busyCancel = new CancellationTokenSource();
        IsBusy = true;
        BusyProgress = 0;
        var progress = new Progress<double>(value =>
        {
            // The last report can arrive after the task ended: it must not overwrite the final message.
            if (!IsBusy)
                return;
            BusyProgress = value;
            Status = string.Format(Text.DownloadingFormat, value);
        });

        try
        {
            await ScriptWriter.DownloadModelAsync(progress, _busyCancel.Token);
            Status = Text.DownloadDone;
        }
        catch (OperationCanceledException)
        {
            Status = Text.Canceled;
        }
        catch (Exception ex)
        {
            Status = string.Format(Text.DownloadFailedFormat, ex.Message);
        }
        finally
        {
            IsModelReady = ScriptWriter.IsModelReady;
            EndBusy();
        }
    }

    [RelayCommand]
    private async Task GenerateTexts()
    {
        var scenes = Project.Scenes.Where(s => !s.IsGenerated && !s.IsOutro).ToList();
        if (scenes.Count == 0)
        {
            Status = Text.NeedScenesForAi;
            return;
        }

        StopPreview();
        var notes = scenes.Select(s => !string.IsNullOrWhiteSpace(s.Note) ? s.Note.Trim() : s.Text.Trim()).ToList();
        var language = VideoLanguage.Code == "es" ? "Spanish" : "English";
        var request = new ScriptRequest(Project.AppName.Trim(), Project.Description.Trim(), language, notes,
            scenes.Select(s => s.ImagePath).ToList());
        var provider = SelectedProvider;
        var model = ApiModel.Length > 0 ? ApiModel : provider.DefaultModel;
        var apiKey = ApiKey;

        _busyCancel = new CancellationTokenSource();
        IsBusy = true;
        IsBusyIndeterminate = true;
        Status = Text.Writing;

        try
        {
            var script = provider.IsCloud
                ? await CloudWriter.WriteAsync(provider, apiKey, model, request, _busyCancel.Token)
                : await _writer.WriteAsync(request, _busyCancel.Token);

            // Writing again replaces the opening and closing scenes from last time.
            foreach (var old in Project.Scenes.Where(s => s.IsGenerated).ToList())
                Project.Scenes.Remove(old);

            for (var i = 0; i < scenes.Count; i++)
                if (script.Captions[i].Length > 0)
                    scenes[i].Text = script.Captions[i];

            var hook = new Scene { Text = script.Hook, Duration = 2.5m, IsGenerated = true };
            if (script.Hook.Length > 0)
                Project.Scenes.Insert(0, hook);
            // The call to action goes on the closing scene: the user's own one if there is one, or a new one.
            if (script.Cta.Length > 0)
            {
                if (Project.Scenes.FirstOrDefault(s => s.IsOutro) is { } outro)
                    outro.Text = script.Cta;
                else
                    Project.Scenes.Add(new Scene { Text = script.Cta, IsOutro = true, IsGenerated = true });
            }

            SelectedScene = Project.Scenes.FirstOrDefault();
            Status = Text.WriteDone;
        }
        catch (OperationCanceledException)
        {
            Status = Text.Canceled;
        }
        catch (BadAnswerException)
        {
            Status = Text.AiBadAnswer;
        }
        catch (Exception ex)
        {
            Status = string.Format(Text.AiFailedFormat, ex.Message);
        }
        finally
        {
            EndBusy();
        }
    }

    private void EndBusy()
    {
        IsBusy = false;
        IsBusyIndeterminate = false;
        _busyCancel?.Dispose();
        _busyCancel = null;
    }

    // ── Export ─────────────────────────────────────────────────────────────

    [RelayCommand]
    private async Task Export()
    {
        if (!HasScenes)
        {
            Status = Text.NeedScenes;
            return;
        }

        var suggested = !string.IsNullOrWhiteSpace(Project.VideoName)
            ? Project.VideoName.Trim()
            : (string.IsNullOrWhiteSpace(Project.AppName) ? "Promo" : Project.AppName.Trim()) + " promo";

        var file = await _storage.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            SuggestedFileName = suggested,
            DefaultExtension = "mp4",
            FileTypeChoices = [new FilePickerFileType(Text.VideoFileType) { Patterns = ["*.mp4"] }],
        });

        if (file?.TryGetLocalPath() is not { } output)
            return;

        StopPreview();
        RefreshPreview();

        // Copy everything now: the user may keep editing while the video is built.
        var video = VideoContent.From(Project);

        _busyCancel = new CancellationTokenSource();
        IsBusy = true;
        BusyProgress = 0;
        LastVideoPath = null;
        var progress = new Progress<double>(value =>
        {
            // The last report can arrive after the task ended: it must not overwrite the final message.
            if (!IsBusy)
                return;
            BusyProgress = value;
            Status = string.Format(Text.ExportingFormat, value);
        });

        try
        {
            await VideoExporter.ExportAsync(video, Project.MusicPath, output, progress, _busyCancel.Token);
            LastVideoPath = output;
            Status = string.Format(Text.ExportDoneFormat, Path.GetFileName(output));
        }
        catch (OperationCanceledException)
        {
            Status = Text.ExportCanceled;
        }
        catch (FfmpegMissingException)
        {
            Status = Text.FfmpegMissing;
        }
        catch (Exception ex)
        {
            Status = string.Format(Text.ExportFailedFormat, ex.Message);
        }
        finally
        {
            EndBusy();
        }
    }

    [RelayCommand]
    public void CancelBusy() => _busyCancel?.Cancel();

    [RelayCommand]
    private void OpenVideo()
    {
        if (LastVideoPath is { } path && File.Exists(path))
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
    }

    // ── Helpers ────────────────────────────────────────────────────────────

    private async Task<List<string>> PickImages(bool allowMultiple)
    {
        var files = await _storage.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            AllowMultiple = allowMultiple,
            FileTypeFilter = [new FilePickerFileType(Text.ImageFileType) { Patterns = ["*.png", "*.jpg", "*.jpeg", "*.webp", "*.bmp"] }],
        });

        return files.Select(f => f.TryGetLocalPath()).OfType<string>().ToList();
    }

    private FilePickerFileType ProjectFileType() =>
        new(Text.ProjectFileType) { Patterns = [$"*.{PromoProject.FileExtension}"] };

    // The summary and the preview follow every change to the project.
    private void AttachProject(PromoProject project)
    {
        project.PropertyChanged += OnProjectPropertyChanged;
        project.Scenes.CollectionChanged += OnScenesChanged;
        foreach (var scene in project.Scenes)
            scene.PropertyChanged += OnScenePropertyChanged;
        OnScenesChanged(null, null);
    }

    private void DetachProject(PromoProject project)
    {
        project.PropertyChanged -= OnProjectPropertyChanged;
        project.Scenes.CollectionChanged -= OnScenesChanged;
        foreach (var scene in project.Scenes)
            scene.PropertyChanged -= OnScenePropertyChanged;
    }

    private void OnProjectPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        IsDirty = true;
        RefreshPreview();
    }

    private void OnScenesChanged(object? sender, NotifyCollectionChangedEventArgs? e)
    {
        if (e?.OldItems is not null)
            foreach (Scene scene in e.OldItems)
                scene.PropertyChanged -= OnScenePropertyChanged;
        if (e?.NewItems is not null)
            foreach (Scene scene in e.NewItems)
                scene.PropertyChanged += OnScenePropertyChanged;

        // Attaching a project replays this with no event: that is not a change by the user.
        if (e is not null)
            IsDirty = true;

        OnPropertyChanged(nameof(HasScenes));
        OnPropertyChanged(nameof(Summary));
        RefreshPreview();
    }

    private void OnScenePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(Scene.IsSelected))
            return;

        IsDirty = true;

        if (e.PropertyName == nameof(Scene.Duration))
            OnPropertyChanged(nameof(Summary));

        RefreshPreview();
    }
}
