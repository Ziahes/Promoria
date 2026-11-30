using System.Collections.ObjectModel;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Promoria.Models;

/// <summary>Everything needed to build one promo video. Saved as a .promoria file (JSON).</summary>
public sealed partial class PromoProject : ObservableObject
{
    public const string FileExtension = "promoria";
    public const string DefaultAccent = "#8B5CF6";

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    [ObservableProperty]
    private string _appName = "";

    [ObservableProperty]
    private string? _logoPath;

    [ObservableProperty]
    private string _accentColor = DefaultAccent;

    [ObservableProperty]
    private string? _musicPath;

    /// <summary>File name suggested when exporting. Empty means "&lt;app name&gt; promo".</summary>
    [ObservableProperty]
    private string _videoName = "";

    /// <summary>Video shape: "9:16", "1:1" or "16:9" (see <see cref="Services.VideoFormat"/>).</summary>
    [ObservableProperty]
    private string _format = Services.VideoFormat.Vertical.Id;

    /// <summary>Where to get the app, shown on the closing scene (e.g. github.com/Ziahes/Skywave).</summary>
    [ObservableProperty]
    private string _link = "";

    /// <summary>Other formats exported together with the main one, as ids like "1:1".</summary>
    [ObservableProperty]
    private List<string> _extraFormats = [];

    /// <summary>Look of the video (see <see cref="Services.VideoStyles"/>).</summary>
    [ObservableProperty]
    private string _style = Services.VideoStyles.Modern;

    /// <summary>How scenes enter and leave (see <see cref="Services.Transitions"/>).</summary>
    [ObservableProperty]
    private string _transition = Services.Transitions.Fade;

    /// <summary>Show the screenshots inside a laptop.</summary>
    [ObservableProperty]
    private bool _deviceFrame;

    /// <summary>Mark the focus area with a glowing frame before the camera zooms in.</summary>
    [ObservableProperty]
    private bool _highlight;

    /// <summary>Read the texts aloud with a natural voice.</summary>
    [ObservableProperty]
    private bool _voiceEnabled;

    /// <summary>Voice to use (a Kokoro voice, or "gemini:" and a Gemini voice). Empty picks the first one.</summary>
    [ObservableProperty]
    private string _voiceName = "";

    /// <summary>What the app does, in the user's words. The AI writes the texts from it.</summary>
    [ObservableProperty]
    private string _description = "";

    /// <summary>Language the AI writes the video in ("en" or "es"). Null follows the interface language.</summary>
    [ObservableProperty]
    private string? _videoLanguage;

    public ObservableCollection<Scene> Scenes { get; set; } = [];

    [JsonIgnore]
    public Bitmap? LogoPreview { get; private set; }

    [JsonIgnore]
    public IBrush AccentBrush => Color.TryParse(AccentColor, out var color) ? new SolidColorBrush(color) : Brushes.Transparent;

    [JsonIgnore]
    public string MusicName => string.IsNullOrEmpty(MusicPath) ? "" : Path.GetFileName(MusicPath);

    [JsonIgnore]
    public bool HasMusic => !string.IsNullOrEmpty(MusicPath);

    partial void OnLogoPathChanged(string? value)
    {
        var old = LogoPreview;
        LogoPreview = ImageLoader.LoadPreview(value, 128);
        OnPropertyChanged(nameof(LogoPreview));
        old?.Dispose();
    }

    partial void OnAccentColorChanged(string value) => OnPropertyChanged(nameof(AccentBrush));

    partial void OnMusicPathChanged(string? value)
    {
        OnPropertyChanged(nameof(MusicName));
        OnPropertyChanged(nameof(HasMusic));
    }

    /// <summary>
    /// Saves the project as JSON. Paths are stored relative to the project file, so a folder with the project
    /// and its images can be moved or shared. Files on another drive keep their full path.
    /// </summary>
    public void Save(string path)
    {
        var folder = Path.GetDirectoryName(Path.GetFullPath(path))!;
        var json = JsonSerializer.SerializeToNode(this, JsonOptions)!.AsObject();

        json[nameof(LogoPath)] = Relative(folder, LogoPath);
        json[nameof(MusicPath)] = Relative(folder, MusicPath);
        foreach (var scene in json[nameof(Scenes)]!.AsArray())
            scene![nameof(Scene.ImagePath)] = Relative(folder, scene[nameof(Scene.ImagePath)]?.GetValue<string>());

        File.WriteAllText(path, json.ToJsonString(JsonOptions));
    }

    public static PromoProject Load(string path)
    {
        var folder = Path.GetDirectoryName(Path.GetFullPath(path))!;
        var project = JsonSerializer.Deserialize<PromoProject>(File.ReadAllText(path)) ?? new PromoProject();

        project.LogoPath = Absolute(folder, project.LogoPath);
        project.MusicPath = Absolute(folder, project.MusicPath);
        foreach (var scene in project.Scenes)
            scene.ImagePath = Absolute(folder, scene.ImagePath);

        return project;
    }

    private static string? Relative(string folder, string? path) =>
        string.IsNullOrEmpty(path) ? path : Path.GetRelativePath(folder, path);

    private static string? Absolute(string folder, string? path) =>
        string.IsNullOrEmpty(path) || Path.IsPathRooted(path) ? path : Path.GetFullPath(Path.Combine(folder, path));
}
