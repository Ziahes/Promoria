using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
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

/// <summary>A format that can be ticked to export it too.</summary>
public sealed partial class FormatToggle(string id, string name, bool isChecked, Action<FormatToggle> changed) : ObservableObject
{
    public string Id { get; } = id;
    public string Name { get; } = name;

    [ObservableProperty]
    private bool _isChecked = isChecked;

    partial void OnIsCheckedChanged(bool value) => changed(this);
}

/// <summary>A choice in a list: the id stored in the project and the name shown.</summary>
public sealed record Option(string Id, string Name)
{
    public override string ToString() => Name;
}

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
        _snapshotTimer.Tick += (_, _) => TakeSnapshot();
        Text = UiText.FromCode(_settings.Language);
        AttachProject(Project);
        ResetHistory();
        SelectedTargetLength = TargetLengthOptions[1];

        // Find out in the background whether the graphics card can export, so the first export does not wait.
        _ = VideoEncoders.DetectAsync();
        _ = CheckForUpdates(silent: true);
    }

    public IReadOnlyList<UiText> Languages => UiText.All;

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
            OnPropertyChanged(nameof(ExtraFormatToggles));
        }
    }

    /// <summary>The formats other than the main one, to tick the ones exported too.</summary>
    public IReadOnlyList<FormatToggle> ExtraFormatToggles =>
        Formats.Where(f => f.Id != Project.Format)
            .Select(f => new FormatToggle(f.Id, f.Name, Project.ExtraFormats.Contains(f.Id), OnExtraFormatToggled))
            .ToList();

    private void OnExtraFormatToggled(FormatToggle toggle)
    {
        var formats = Project.ExtraFormats.Where(id => id != toggle.Id).ToList();
        if (toggle.IsChecked)
            formats.Add(toggle.Id);
        Project.ExtraFormats = formats;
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

    public IReadOnlyList<Option> TextAnimationOptions =>
    [
        new(TextAnimations.Rise, Text.AnimationRise),
        new(TextAnimations.Typewriter, Text.AnimationTypewriter),
        new(TextAnimations.Words, Text.AnimationWords),
        new(TextAnimations.Slide, Text.AnimationSlide),
        new(TextAnimations.Bounce, Text.AnimationBounce),
    ];

    public Option SelectedTextAnimation
    {
        get => TextAnimationOptions.FirstOrDefault(o => o.Id == Project.TextAnimation) ?? TextAnimationOptions[0];
        set
        {
            if (value is null || value.Id == Project.TextAnimation)
                return;
            Project.TextAnimation = value.Id;
            OnPropertyChanged();
        }
    }

    public IReadOnlyList<Option> BackgroundOptions =>
    [
        new(Backgrounds.Still, Text.BackgroundStill),
        new(Backgrounds.Flow, Text.BackgroundFlow),
        new(Backgrounds.Particles, Text.BackgroundParticles),
        new(Backgrounds.Lights, Text.BackgroundLights),
    ];

    public Option SelectedBackground
    {
        get => BackgroundOptions.FirstOrDefault(o => o.Id == Project.Background) ?? BackgroundOptions[0];
        set
        {
            if (value is null || value.Id == Project.Background)
                return;
            Project.Background = value.Id;
            OnPropertyChanged();
        }
    }

    public IReadOnlyList<Option> FpsOptions =>
    [
        new("30", Text.Fps30),
        new("60", Text.Fps60),
    ];

    public Option SelectedFps
    {
        get => FpsOptions.FirstOrDefault(o => o.Id == Project.Fps.ToString()) ?? FpsOptions[0];
        set
        {
            if (value is null || value.Id == Project.Fps.ToString())
                return;
            Project.Fps = int.Parse(value.Id);
            OnPropertyChanged();
        }
    }

    public IReadOnlyList<Option> MusicSourceOptions =>
    [
        new(MusicSources.Generated, Text.MusicGenerated),
        new(MusicSources.File, Text.MusicOwnFile),
        new(MusicSources.None, Text.NoMusic),
    ];

    public Option SelectedMusicSource
    {
        get => MusicSourceOptions.FirstOrDefault(o => o.Id == Project.MusicSource) ?? MusicSourceOptions[0];
        set
        {
            if (value is null || value.Id == Project.MusicSource)
                return;
            Project.MusicSource = value.Id;
            OnPropertyChanged();
        }
    }

    public IReadOnlyList<Option> MusicStyleOptions =>
    [
        new(MusicStyles.Energy, Text.MusicEnergy),
        new(MusicStyles.Tech, Text.MusicTech),
        new(MusicStyles.Chill, Text.MusicChill),
        new(MusicStyles.Epic, Text.MusicEpic),
    ];

    public Option SelectedMusicStyle
    {
        get => MusicStyleOptions.FirstOrDefault(o => o.Id == Project.MusicStyle) ?? MusicStyleOptions[0];
        set
        {
            if (value is null || value.Id == Project.MusicStyle)
                return;
            Project.MusicStyle = value.Id;
            OnPropertyChanged();
        }
    }

    [RelayCommand]
    private void NewMusicVariation() => Project.MusicSeed = Random.Shared.Next();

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

    /// <summary>Shows what the review before exporting found; true means export anyway.</summary>
    public Func<IReadOnlyList<string>, Task<bool>>? ConfirmReview { get; set; }

    [ObservableProperty]
    private Scene? _selectedScene;

    [ObservableProperty]
    private Bitmap? _previewImage;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PlayLabel))]
    private bool _isPreviewPlaying;

    /// <summary>How far the preview playback is, 0 to 100.</summary>
    [ObservableProperty]
    private double _playProgress;

    [ObservableProperty]
    private string _playTime = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsIdle))]
    private bool _isBusy;

    [ObservableProperty]
    private double _busyProgress;

    [ObservableProperty]
    private bool _isBusyIndeterminate;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanGenerate), nameof(ShowModelDownload), nameof(AiStatusText),
        nameof(EditModelReady), nameof(EditModelMissing))]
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

    // ── AI settings in use ─────────────────────────────────────────────────

    public IReadOnlyList<AiProvider> Providers => AiProvider.All;

    public AiProvider SelectedProvider => AiProvider.FromId(_settings.AiProvider);

    /// <summary>API key of the selected cloud service, decrypted only while it is used.</summary>
    public string ApiKey => SettingsStore.Unprotect(_settings.ApiKeys.GetValueOrDefault(SelectedProvider.Id));

    public string ApiModel => _settings.ApiModels.GetValueOrDefault(SelectedProvider.Id) ?? "";

    public bool IsCloudProvider => SelectedProvider.IsCloud;

    public bool CanGenerate => IsCloudProvider ? ApiKey.Length > 0 : IsModelReady;

    public bool ShowModelDownload => !IsCloudProvider && !IsModelReady;

    public string AiStatusText => IsCloudProvider
        ? string.Format(ApiKey.Length > 0 ? Text.UsingCloudFormat : Text.NeedApiKey, SelectedProvider.Name)
        : IsModelReady ? Text.ModelReady : Text.ModelMissing;

    private void OnAiSettingsChanged()
    {
        foreach (var name in new[] { nameof(SelectedProvider), nameof(IsCloudProvider),
                     nameof(CanGenerate), nameof(ShowModelDownload), nameof(AiStatusText), nameof(EditProviderNote),
                     nameof(EditModelReady), nameof(EditModelMissing) })
            OnPropertyChanged(name);
    }

    // ── Settings panel ─────────────────────────────────────────────────────
    // The panel edits copies; nothing changes until Save, and Cancel throws the copies away.

    public const int SettingsTabGeneral = 0;
    public const int SettingsTabAi = 1;
    public const int SettingsTabAbout = 3;

    private Dictionary<string, string> _editKeys = [];
    private Dictionary<string, string> _editModels = [];

    [ObservableProperty]
    private bool _isSettingsOpen;

    [ObservableProperty]
    private int _settingsTabIndex;

    [ObservableProperty]
    private UiText _editLanguage = UiText.English;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EditApiKey), nameof(EditApiModel), nameof(EditIsCloud), nameof(EditProviderNote),
        nameof(EditModelReady), nameof(EditModelMissing))]
    private AiProvider _editProvider = AiProvider.All[0];

    public bool EditIsCloud => EditProvider.IsCloud;

    public bool EditModelReady => !EditProvider.IsCloud && IsModelReady;

    public bool EditModelMissing => !EditProvider.IsCloud && !IsModelReady;

    public string EditProviderNote => EditProvider.IsCloud ? string.Format(Text.CloudNoteFormat, EditProvider.Name) : Text.LocalNote;

    public string EditApiKey
    {
        get => _editKeys.GetValueOrDefault(EditProvider.Id) ?? "";
        set => _editKeys[EditProvider.Id] = value?.Trim() ?? "";
    }

    public string EditApiModel
    {
        get => _editModels.GetValueOrDefault(EditProvider.Id) ?? "";
        set => _editModels[EditProvider.Id] = value?.Trim() ?? "";
    }

    /// <summary>Opens the settings panel on a tab, with copies of the current settings to edit.</summary>
    [RelayCommand]
    private void OpenSettings(string? tab)
    {
        EditLanguage = Text;
        EditUseGraphicsCard = _settings.UseGraphicsCard;
        _ = ShowGraphicsCard();
        _editKeys = AiProvider.All.Where(p => p.IsCloud)
            .ToDictionary(p => p.Id, p => SettingsStore.Unprotect(_settings.ApiKeys.GetValueOrDefault(p.Id)));
        _editModels = new Dictionary<string, string>(_settings.ApiModels);
        EditProvider = SelectedProvider;
        OnPropertyChanged(nameof(EditApiKey));
        OnPropertyChanged(nameof(EditApiModel));

        SettingsTabIndex = tab switch
        {
            "ai" => SettingsTabAi,
            "about" => SettingsTabAbout,
            _ => SettingsTabGeneral,
        };
        IsSettingsOpen = true;
    }

    [RelayCommand]
    private void SaveSettings()
    {
        _settings.AiProvider = EditProvider.Id;
        _settings.ApiKeys = _editKeys.Where(k => k.Value.Length > 0)
            .ToDictionary(k => k.Key, k => SettingsStore.Protect(k.Value));
        _settings.ApiModels = _editModels.Where(m => m.Value.Length > 0).ToDictionary(m => m.Key, m => m.Value);
        _settings.UseGraphicsCard = EditUseGraphicsCard;

        // Setting Text saves the settings file too.
        if (EditLanguage != Text)
            Text = EditLanguage;
        else
            SettingsStore.Save(_settings);

        OnAiSettingsChanged();
        OnVoiceChanged();
        IsSettingsOpen = false;
    }

    [RelayCommand]
    private void CancelSettings() => IsSettingsOpen = false;

    // ── Graphics card ──────────────────────────────────────────────────────

    [ObservableProperty]
    private bool _editUseGraphicsCard = true;

    [ObservableProperty]
    private string _graphicsCardText = "";

    // Once the card fails on a video, the rest of this run uses the processor.
    private bool _graphicsCardFailed;

    private async Task ShowGraphicsCard()
    {
        GraphicsCardText = Text.GpuChecking;
        var encoder = await VideoEncoders.DetectAsync();
        GraphicsCardText = encoder is null ? Text.GpuNone : string.Format(Text.GpuDetectedFormat, encoder.Name);
    }

    // ── Length ─────────────────────────────────────────────────────────────

    public IReadOnlyList<Option> TargetLengthOptions { get; } =
        [new("15", "15 s"), new("30", "30 s"), new("45", "45 s"), new("60", "60 s"), new("90", "90 s")];

    [ObservableProperty]
    private Option? _selectedTargetLength;

    /// <summary>Shares the chosen length between the scenes, giving each the time its text and zooms need.</summary>
    [RelayCommand]
    private void FitLength()
    {
        if (!HasScenes || SelectedTargetLength is not { } target)
            return;

        var seconds = double.Parse(target.Id);
        var opening = VideoContent.From(Project).HasIntro ? VideoContent.IntroSeconds : 0;
        var needed = DurationPlanner.Fit(Project.Scenes, seconds - opening) + opening;
        Status = needed > seconds
            ? string.Format(Text.FitTooShortFormat, seconds, Math.Ceiling(needed))
            : string.Format(Text.FitDoneFormat, seconds);
    }

    /// <summary>The shortcuts tab: keys and what they do, one per line of the localized text.</summary>
    public IReadOnlyList<Option> ShortcutList =>
        Text.ShortcutsHelp.Split('\n').Select(line => line.Split('\t')).Select(p => new Option(p[0], p.Length > 1 ? p[1] : "")).ToList();

    [RelayCommand]
    private void OpenKeyPage()
    {
        if (EditProvider.KeyPage.Length > 0)
            Process.Start(new ProcessStartInfo(EditProvider.KeyPage) { UseShellExecute = true });
    }

    [RelayCommand]
    private void OpenGitHub() =>
        Process.Start(new ProcessStartInfo($"https://github.com/{UpdateChecker.Repository}") { UseShellExecute = true });

    [RelayCommand]
    private void OpenKofi() =>
        Process.Start(new ProcessStartInfo("https://ko-fi.com/ziahes") { UseShellExecute = true });

    /// <summary>Language the AI writes in. Stored in the project as a code.</summary>
    public UiText VideoLanguage
    {
        get => UiText.FromCode(Project.VideoLanguage);
        set
        {
            // The list sets the shown default when it loads: that is not a change by the user.
            if (value is null || value.Code == VideoLanguage.Code)
                return;
            Project.VideoLanguage = value.Code;
            OnPropertyChanged();
            OnVoiceChanged();
        }
    }

    partial void OnTextChanged(UiText value)
    {
        _settings.Language = value.Code;
        SettingsStore.Save(_settings);
        OnPropertyChanged(nameof(Summary));
        OnPropertyChanged(nameof(PlayLabel));
        OnPropertyChanged(nameof(AiStatusText));
        OnPropertyChanged(nameof(EditProviderNote));
        OnPropertyChanged(nameof(ShortcutList));
        foreach (var name in new[] { nameof(Formats), nameof(SelectedFormat), nameof(ExtraFormatToggles), nameof(Styles), nameof(SelectedStyle),
                     nameof(TransitionOptions), nameof(SelectedTransition), nameof(UpdateButtonText),
                     nameof(TextAnimationOptions), nameof(SelectedTextAnimation),
                     nameof(BackgroundOptions), nameof(SelectedBackground), nameof(FpsOptions), nameof(SelectedFps),
                     nameof(MusicSourceOptions), nameof(SelectedMusicSource), nameof(MusicStyleOptions), nameof(SelectedMusicStyle),
                     nameof(SelectedVoice) })
            OnPropertyChanged(name);
    }

    partial void OnProjectChanged(PromoProject? oldValue, PromoProject newValue)
    {
        StopPreview();
        if (oldValue is not null)
            DetachProject(oldValue);
        AttachProject(newValue);
        SelectedScene = newValue.Scenes.FirstOrDefault();
        RefreshProjectChoices();

        // A new or opened project starts its own history; going back in history keeps it.
        if (!_restoringHistory)
            ResetHistory();
    }

    // ── Undo and redo ──────────────────────────────────────────────────────

    private const int HistoryLimit = 100;

    // The project as it was after each change, oldest first. Changes made in quick succession (typing, dragging a
    // slider) are grouped into one step by waiting a moment before taking the snapshot.
    private readonly List<string> _history = [];
    private readonly DispatcherTimer _snapshotTimer = new() { Interval = TimeSpan.FromMilliseconds(600) };
    private int _historyIndex = -1;
    private bool _restoringHistory;

    public bool CanUndo => _historyIndex > 0 || _snapshotTimer.IsEnabled;

    public bool CanRedo => _historyIndex < _history.Count - 1 && !_snapshotTimer.IsEnabled;

    private string Snapshot() => JsonSerializer.Serialize(Project);

    private void ResetHistory()
    {
        _snapshotTimer.Stop();
        _history.Clear();
        _history.Add(Snapshot());
        _historyIndex = 0;
        OnHistoryChanged();
    }

    /// <summary>Called on every change by the user: the snapshot is taken once the changes stop for a moment.</summary>
    private void ScheduleSnapshot()
    {
        if (_restoringHistory)
            return;

        _snapshotTimer.Stop();
        _snapshotTimer.Start();
        OnHistoryChanged();
    }

    private void TakeSnapshot()
    {
        _snapshotTimer.Stop();
        var snapshot = Snapshot();
        if (_historyIndex >= 0 && _history[_historyIndex] == snapshot)
        {
            OnHistoryChanged();
            return;
        }

        // A new change after going back drops the steps that were undone.
        _history.RemoveRange(_historyIndex + 1, _history.Count - _historyIndex - 1);
        _history.Add(snapshot);
        if (_history.Count > HistoryLimit)
            _history.RemoveAt(0);
        _historyIndex = _history.Count - 1;
        OnHistoryChanged();
    }

    [RelayCommand]
    private void Undo()
    {
        if (_snapshotTimer.IsEnabled)
            TakeSnapshot();
        if (_historyIndex <= 0)
            return;

        _historyIndex--;
        RestoreSnapshot();
    }

    [RelayCommand]
    private void Redo()
    {
        if (_snapshotTimer.IsEnabled)
            TakeSnapshot();
        if (_historyIndex >= _history.Count - 1)
            return;

        _historyIndex++;
        RestoreSnapshot();
    }

    private void RestoreSnapshot()
    {
        if (JsonSerializer.Deserialize<PromoProject>(_history[_historyIndex]) is not { } restored)
            return;

        var selected = SelectedScene is null ? -1 : Project.Scenes.IndexOf(SelectedScene);
        _restoringHistory = true;
        try
        {
            Project = restored;
        }
        finally
        {
            _restoringHistory = false;
        }

        if (selected >= 0 && Project.Scenes.Count > 0)
            SelectedScene = Project.Scenes[Math.Min(selected, Project.Scenes.Count - 1)];
        IsDirty = true;
        OnHistoryChanged();
    }

    private void OnHistoryChanged()
    {
        OnPropertyChanged(nameof(CanUndo));
        OnPropertyChanged(nameof(CanRedo));
    }

    /// <summary>The lists that show a project setting must show the project's value again.</summary>
    private void RefreshProjectChoices()
    {
        OnPropertyChanged(nameof(VideoLanguage));
        OnPropertyChanged(nameof(SelectedFormat));
        OnPropertyChanged(nameof(ExtraFormatToggles));
        OnPropertyChanged(nameof(SelectedStyle));
        OnPropertyChanged(nameof(SelectedTransition));
        OnPropertyChanged(nameof(SelectedTextAnimation));
        OnPropertyChanged(nameof(SelectedBackground));
        OnPropertyChanged(nameof(SelectedFps));
        OnPropertyChanged(nameof(SelectedMusicSource));
        OnPropertyChanged(nameof(SelectedMusicStyle));
        OnVoiceChanged();
    }

    // ── Brand templates ────────────────────────────────────────────────────

    public ObservableCollection<BrandTemplate> Templates { get; } = new(TemplateStore.Load());

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelectedTemplate))]
    private BrandTemplate? _selectedTemplate;

    public bool HasTemplates => Templates.Count > 0;

    public bool HasSelectedTemplate => SelectedTemplate is not null;

    /// <summary>Saves the current look as a template named after the app; a template with that name is replaced.</summary>
    [RelayCommand]
    private void SaveTemplate()
    {
        var name = string.IsNullOrWhiteSpace(Project.AppName) ? Text.TemplateLabel : Project.AppName.Trim();
        var template = BrandTemplate.From(Project, name);
        var existing = Templates.FirstOrDefault(t => string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase));
        if (existing is not null)
            Templates[Templates.IndexOf(existing)] = template;
        else
            Templates.Add(template);

        if (StoreTemplates())
        {
            SelectedTemplate = template;
            Status = string.Format(Text.TemplateSavedFormat, name);
        }
    }

    [RelayCommand]
    private void ApplyTemplate()
    {
        if (SelectedTemplate is not { } template)
            return;

        StopPreview();
        template.ApplyTo(Project);
        RefreshProjectChoices();
        RefreshPreview();
        Status = string.Format(Text.TemplateAppliedFormat, template.Name);
    }

    [RelayCommand]
    private void DeleteTemplate()
    {
        if (SelectedTemplate is not { } template)
            return;

        Templates.Remove(template);
        SelectedTemplate = Templates.FirstOrDefault();
        StoreTemplates();
    }

    private bool StoreTemplates()
    {
        OnPropertyChanged(nameof(HasTemplates));
        try
        {
            TemplateStore.Save(Templates);
            return true;
        }
        catch (Exception ex)
        {
            Status = string.Format(Text.TemplateSaveFailedFormat, ex.Message);
            return false;
        }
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

    /// <summary>Takes the name, description, address and logo from the GitHub repository in the link field.</summary>
    [RelayCommand]
    private async Task FillFromGitHub()
    {
        if (GitHubImport.Parse(Project.Link) is not { } repository)
        {
            Status = Text.GitHubNeedLink;
            return;
        }

        var (owner, repo) = repository;

        if (IsBusy)
            return;

        _busyCancel = new CancellationTokenSource();
        IsBusy = true;
        IsBusyIndeterminate = true;
        Status = Text.GitHubReading;
        try
        {
            var info = await GitHubImport.FetchAsync(owner, repo, _busyCancel.Token);
            Project.AppName = info.Name;
            Project.Link = info.Url;
            if (info.Description.Length > 0)
                Project.Description = info.Description;
            if (info.LogoPath is { } logo)
            {
                Project.LogoPath = logo;
                if (ColorExtractor.FromImage(logo) is { } color)
                    Project.AccentColor = color;
            }

            Status = string.Format(info.LogoPath is null ? Text.GitHubDoneNoLogoFormat : Text.GitHubDoneFormat, $"{owner}/{repo}");
        }
        catch (OperationCanceledException)
        {
            Status = Text.Canceled;
        }
        catch (RepositoryNotFoundException)
        {
            Status = Text.GitHubNotFound;
        }
        catch (Exception ex)
        {
            Status = string.Format(Text.GitHubFailedFormat, ex.Message);
        }
        finally
        {
            EndBusy();
        }
    }

    [RelayCommand]
    private async Task ChooseMusic()
    {
        var files = await _storage.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            FileTypeFilter = [new FilePickerFileType(Text.AudioFileType) { Patterns = ["*.mp3", "*.wav", "*.ogg", "*.m4a", "*.flac"] }],
        });

        if (files.Count > 0 && files[0].TryGetLocalPath() is { } path)
        {
            Project.MusicPath = path;
            Project.MusicSource = MusicSources.File;
            OnPropertyChanged(nameof(SelectedMusicSource));
        }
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
            var scene = NewScene(path);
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
        var scene = NewScene(path);
        Project.Scenes.Add(scene);
        SelectedScene = scene;
    }

    /// <summary>A scene for a screenshot or a clip; a clip's scene lasts as long as the clip.</summary>
    private static Scene NewScene(string path)
    {
        var scene = new Scene { ImagePath = path };
        if (scene.IsVideo)
            scene.Duration = VideoClips.SceneSeconds(path);
        return scene;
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

        // The old focus areas belonged to the old screenshot.
        scene.FocusAreas = [];
        scene.ImagePath = path;
        if (scene.IsVideo)
            scene.Duration = VideoClips.SceneSeconds(path);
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

    /// <summary>A copy of the scene right after it, to show the same screen with another text or zoom.</summary>
    [RelayCommand]
    private void DuplicateScene(Scene? scene)
    {
        scene ??= SelectedScene;
        if (scene is null || scene.IsOutro)
            return;

        var copy = new Scene
        {
            ImagePath = scene.ImagePath,
            Text = scene.Text,
            Note = scene.Note,
            Duration = scene.Duration,
            FocusAreas = [.. scene.FocusAreas],
        };
        Project.Scenes.Insert(Project.Scenes.IndexOf(scene) + 1, copy);
        SelectedScene = copy;
    }

    /// <summary>
    /// Replaces the scene's screenshot with the part the user kept. The focus areas move with the picture;
    /// those that were cut off are dropped.
    /// </summary>
    public void CropScene(Scene scene, FocusArea keep)
    {
        if (scene.ImagePath is not { } path)
            return;

        try
        {
            var cropped = WindowCapture.Crop(path, keep.X, keep.Y, keep.Width, keep.Height);
            var areas = new List<FocusArea>();
            foreach (var area in scene.FocusAreas)
            {
                var left = Math.Max(0, (area.X - keep.X) / keep.Width);
                var top = Math.Max(0, (area.Y - keep.Y) / keep.Height);
                var right = Math.Min(1, (area.X + area.Width - keep.X) / keep.Width);
                var bottom = Math.Min(1, (area.Y + area.Height - keep.Y) / keep.Height);
                if (right - left >= 0.03 && bottom - top >= 0.03)
                    areas.Add(new FocusArea(left, top, right - left, bottom - top));
            }

            scene.ImagePath = cropped;
            scene.FocusAreas = areas;
            RefreshPreview();
        }
        catch (Exception ex)
        {
            Status = string.Format(Text.CropFailedFormat, ex.Message);
        }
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

    [ObservableProperty]
    private bool _isPreparingAudio;

    // Counts preview starts and stops, so audio that finishes preparing after the user pressed stop is not played.
    private int _previewRun;

    // Pressing again while the audio is being prepared must be possible, to cancel it.
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task TogglePreview()
    {
        if (IsPreviewPlaying || IsPreparingAudio)
        {
            StopPreview();
            RefreshPreview();
            return;
        }

        if (!HasScenes)
            return;

        var run = ++_previewRun;
        var video = VideoContent.From(Project);
        byte[]? voice = null;
        byte[]? music = null;
        var withVoice = Project.VoiceEnabled && VoiceId.Length > 0 && !NeedsVoiceDownload;
        var makeMusic = MusicMaker();
        var withMusic = makeMusic is not null;
        var musicGain = Project.MusicVolume / 100;
        var voiceGain = Project.VoiceVolume / 100;

        // The preview plays the voice and the music too: it is the best way to check them before exporting.
        if (withVoice || withMusic)
        {
            IsPreparingAudio = true;
            var previous = Status;
            Status = withVoice ? Text.PreparingVoice : Text.ComposingMusic;
            try
            {
                if (withVoice)
                    (video, voice) = await VoiceOver.BuildTrackAsync(video, VoiceId, GeminiKey, CancellationToken.None);
                if (withMusic)
                {
                    // The voice can make scenes longer, so the music is made for the final lengths.
                    var durations = video.Scenes.Select(s => s.Duration).ToList();
                    var spoken = voice;
                    music = await Task.Run(() =>
                    {
                        var composed = makeMusic!(durations);
                        return spoken is null
                            ? MusicGenerator.ApplyGain(composed, musicGain)
                            : MusicGenerator.MixWithVoice(composed, spoken, musicGain, voiceGain);
                    });
                }

                Status = previous;
            }
            catch (Exception ex)
            {
                Status = string.Format(Text.ExportFailedFormat, ex.Message);
            }
            finally
            {
                IsPreparingAudio = false;
            }
        }

        if (run != _previewRun)
            return;

        _playing = video;
        if (music is not null)
            VoiceOver.Play(music, MusicGenerator.SampleRate, MusicGenerator.Channels);
        else if (voice is not null)
            VoiceOver.Play(MusicGenerator.ApplyGain(voice, voiceGain));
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

        PlayProgress = time * 100 / _playing.TotalSeconds;
        PlayTime = $"{TimeSpan.FromSeconds(time):m\\:ss} / {TimeSpan.FromSeconds(_playing.TotalSeconds):m\\:ss}";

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
        _previewRun++;
        VoiceOver.Stop();
        _playTimer.Stop();
        _playClock.Reset();
        _playing = null;
        IsPreviewPlaying = false;
        PlayProgress = 0;
        PlayTime = "";
    }

    /// <summary>Shows the selected scene as it looks once the camera has settled.</summary>
    private void RefreshPreview()
    {
        if (IsPreviewPlaying)
            return;

        var video = VideoContent.From(Project);
        var index = SelectedScene is null ? -1 : Project.Scenes.IndexOf(SelectedScene);

        // The opening with the logo is not one of the project's scenes, so the others come one later.
        if (index >= 0 && video.HasIntro)
            index++;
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
            scenes.Select(s => s.StillPath).ToList());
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

        if (NeedsVoiceDownload)
        {
            Status = Text.VoiceMissing;
            return;
        }

        // Catch what usually goes wrong before spending minutes on the export.
        var issues = ProjectReview.Check(Project, Text);
        if (issues.Count > 0 && ConfirmReview is not null && !await ConfirmReview(issues))
            return;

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
        string? music = null;
        var makeMusic = MusicMaker();
        var fps = Project.Fps;
        var encoder = _settings.UseGraphicsCard && !_graphicsCardFailed ? await VideoEncoders.DetectAsync() : null;
        var musicVolume = Project.MusicVolume / 100;
        var voiceVolume = Project.VoiceVolume / 100;
        var voiceEnabled = Project.VoiceEnabled;
        var voiceId = VoiceId;
        var geminiKey = GeminiKey;
        string? voicePath = null;
        byte[]? voiceTrack = null;

        _busyCancel = new CancellationTokenSource();
        IsBusy = true;
        BusyProgress = 0;
        LastVideoPath = null;
        // The main format first, then the others ticked, each saved next to the first one.
        var formats = new[] { video.Format }
            .Concat(Project.ExtraFormats.Select(VideoFormat.FromId))
            .Distinct()
            .ToList();
        var outputs = formats.Select((f, i) => i == 0 ? output : Path.Combine(
            Path.GetDirectoryName(output)!,
            $"{Path.GetFileNameWithoutExtension(output)} ({f.Id.Replace(':', 'x')}).mp4")).ToList();
        var current = 0;

        var progress = new Progress<double>(value =>
        {
            // The last report can arrive after the task ended: it must not overwrite the final message.
            if (!IsBusy)
                return;
            BusyProgress = (current * 100 + value) / formats.Count;
            Status = formats.Count == 1
                ? string.Format(Text.ExportingFormat, value)
                : string.Format(Text.ExportingManyFormat, current + 1, formats.Count, value);
        });

        try
        {
            if (voiceEnabled && voiceId.Length > 0)
            {
                Status = Text.RecordingVoice;
                voicePath = Path.Combine(Path.GetTempPath(), $"promoria-voice-{Guid.NewGuid():N}.wav");
                (video, voiceTrack) = await VoiceOver.RecordAsync(video, voiceId, geminiKey, voicePath, _busyCancel.Token);
            }

            if (makeMusic is not null)
            {
                Status = Text.ComposingMusic;
                music = Path.Combine(Path.GetTempPath(), $"promoria-music-{Guid.NewGuid():N}.wav");
                var durations = video.Scenes.Select(s => s.Duration).ToList();
                var musicPath = music;
                var spoken = voiceTrack;
                await Task.Run(() =>
                {
                    // The music is lowered under the voice here, exactly as the preview plays it.
                    var track = makeMusic(durations);
                    MusicGenerator.WriteWav(musicPath, spoken is null ? track : MusicGenerator.DuckUnderVoice(track, spoken));
                }, _busyCancel.Token);
            }

            for (current = 0; current < formats.Count; current++)
            {
                try
                {
                    await VideoExporter.ExportAsync(video with { Format = formats[current] }, music, voicePath, outputs[current], progress,
                        _busyCancel.Token, musicVolume, voiceVolume, fps, encoder);
                }
                catch (InvalidOperationException) when (encoder is not null)
                {
                    // Some cards or drivers refuse a size or a setting: the processor always works.
                    _graphicsCardFailed = true;
                    encoder = null;
                    Status = Text.GpuFallback;
                    await VideoExporter.ExportAsync(video with { Format = formats[current] }, music, voicePath, outputs[current], progress,
                        _busyCancel.Token, musicVolume, voiceVolume, fps);
                }
            }

            LastVideoPath = output;
            Status = formats.Count == 1
                ? string.Format(Text.ExportDoneFormat, Path.GetFileName(output))
                : string.Format(Text.ExportDoneManyFormat, formats.Count, Path.GetFileName(Path.GetDirectoryName(output)));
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
            if (voicePath is not null)
            {
                try { File.Delete(voicePath); } catch { /* temp file: Windows cleans it up eventually */ }
            }

            if (music is not null)
            {
                try { File.Delete(music); } catch { /* temp file, as above */ }
            }
        }
    }

    /// <summary>
    /// Makes the music track for given scene lengths, from the project's settings as they are now:
    /// composed, or the user's own file; null when the video has no music.
    /// </summary>
    private Func<IReadOnlyList<double>, byte[]>? MusicMaker()
    {
        var style = Project.MusicStyle;
        var seed = Project.MusicSeed;
        var path = Project.MusicPath;
        if (Project.IsMusicGenerated)
            return durations => MusicGenerator.Compose(durations, style, seed);
        if (Project.IsMusicFile && !string.IsNullOrEmpty(path) && File.Exists(path))
            return durations => MusicGenerator.LoadFile(path, durations.Sum());
        return null;
    }

    // ── Voice ──────────────────────────────────────────────────────────────

    private string GeminiKey => SettingsStore.Unprotect(_settings.ApiKeys.GetValueOrDefault("gemini"));

    private IReadOnlyList<Option>? _voices;

    /// <summary>
    /// Natural voices for the video's language, plus Gemini's when there is a Gemini key. The same list is kept
    /// until it really changes: a new list would make the dropdown lose the voice just picked.
    /// </summary>
    public IReadOnlyList<Option> Voices =>
        _voices ??= VoiceOver.Voices(VideoLanguage.Code, GeminiKey.Length > 0).Select(v => new Option(v.Id, v.Label)).ToList();

    public Option? SelectedVoice
    {
        get => Voices.FirstOrDefault(v => v.Id == Project.VoiceName) ?? Voices.FirstOrDefault();
        set
        {
            // The list sets the shown default when it loads: that is not a change by the user.
            if (value is null || value.Id == SelectedVoice?.Id)
                return;
            Project.VoiceName = value.Id;
            OnVoiceStateChanged();
        }
    }

    private string VoiceId => SelectedVoice?.Id ?? "";

    private bool IsCloudVoice => VoiceId.StartsWith(VoiceOver.GeminiPrefix, StringComparison.Ordinal);

    /// <summary>The local voices need their one-time download before they can be used.</summary>
    public bool NeedsVoiceDownload => Project.VoiceEnabled && !IsCloudVoice && !VoiceOver.IsKokoroReady;

    public bool CanListenVoice => SelectedVoice is not null && !NeedsVoiceDownload;

    /// <summary>The list of voices may be different now (language, Gemini key, download): build it again.</summary>
    private void OnVoiceChanged()
    {
        _voices = null;
        OnPropertyChanged(nameof(Voices));
        OnVoiceStateChanged();
    }

    private void OnVoiceStateChanged()
    {
        foreach (var name in new[] { nameof(SelectedVoice), nameof(NeedsVoiceDownload), nameof(CanListenVoice) })
            OnPropertyChanged(name);
    }

    [RelayCommand]
    private async Task DownloadVoices()
    {
        _busyCancel = new CancellationTokenSource();
        IsBusy = true;
        BusyProgress = 0;
        var progress = new Progress<double>(value =>
        {
            if (!IsBusy)
                return;
            BusyProgress = value;
            Status = string.Format(Text.VoiceDownloadingFormat, value);
        });

        try
        {
            await VoiceOver.DownloadKokoroAsync(progress, _busyCancel.Token);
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
            EndBusy();
            OnVoiceChanged();
        }
    }

    [RelayCommand]
    private async Task ListenVoice()
    {
        var sample = Project.Scenes.Select(s => s.Text).FirstOrDefault(t => !string.IsNullOrWhiteSpace(t))
                     ?? (Project.AppName.Length > 0 ? Project.AppName : "Promoria");
        try
        {
            await VoiceOver.PreviewAsync(sample, VoiceId, GeminiKey, CancellationToken.None);
        }
        catch (Exception ex)
        {
            Status = string.Format(Text.ExportFailedFormat, ex.Message);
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
            FileTypeFilter =
            [
                new FilePickerFileType(Text.ImageOrClipFileType) { Patterns = [.. ImagePatterns, .. ClipPatterns] },
                new FilePickerFileType(Text.ImageFileType) { Patterns = ImagePatterns },
                new FilePickerFileType(Text.ClipFileType) { Patterns = ClipPatterns },
            ],
        });

        return files.Select(f => f.TryGetLocalPath()).OfType<string>().ToList();
    }

    private static readonly string[] ImagePatterns = ["*.png", "*.jpg", "*.jpeg", "*.webp", "*.bmp"];
    private static readonly string[] ClipPatterns = VideoClips.Extensions.Select(e => "*" + e).ToArray();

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
        ScheduleSnapshot();
        if (e.PropertyName == nameof(PromoProject.VoiceEnabled))
            OnVoiceStateChanged();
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
        {
            IsDirty = true;
            ScheduleSnapshot();
        }

        OnPropertyChanged(nameof(HasScenes));
        OnPropertyChanged(nameof(Summary));
        RefreshPreview();
    }

    private void OnScenePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(Scene.IsSelected))
            return;

        IsDirty = true;
        ScheduleSnapshot();

        if (e.PropertyName == nameof(Scene.Duration))
            OnPropertyChanged(nameof(Summary));

        RefreshPreview();
    }
}
