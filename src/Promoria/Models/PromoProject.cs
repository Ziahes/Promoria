using System.Collections.ObjectModel;
using System.Text.Json;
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

    // shortcut: paths are stored as absolute paths, so moving the images breaks the project; store them relative to the project file if users need to move projects.
    [ObservableProperty]
    private string? _logoPath;

    [ObservableProperty]
    private string _accentColor = DefaultAccent;

    [ObservableProperty]
    private string? _musicPath;

    /// <summary>File name suggested when exporting. Empty means "&lt;app name&gt; promo".</summary>
    [ObservableProperty]
    private string _videoName = "";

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

    public void Save(string path) => File.WriteAllText(path, JsonSerializer.Serialize(this, JsonOptions));

    public static PromoProject Load(string path) =>
        JsonSerializer.Deserialize<PromoProject>(File.ReadAllText(path)) ?? new PromoProject();
}
