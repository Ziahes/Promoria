using System.Text.Json.Serialization;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Promoria.Models;

/// <summary>One screen of the video: a screenshot, a caption and how long it stays.</summary>
public sealed partial class Scene : ObservableObject
{
    [ObservableProperty]
    private string? _imagePath;

    [ObservableProperty]
    private string _text = "";

    [ObservableProperty]
    private decimal _duration = 3;

    /// <summary>What the screen shows, in the user's words. Only used to tell the AI what to write.</summary>
    [ObservableProperty]
    private string _note = "";

    /// <summary>True for the opening and closing scenes written by the AI; writing again replaces them.</summary>
    public bool IsGenerated { get; set; }

    /// <summary>The closing scene: big logo, app name, this scene's text and the download link.</summary>
    public bool IsOutro { get; set; }

    /// <summary>The note for the AI only makes sense on the user's own screens.</summary>
    [JsonIgnore]
    public bool ShowNote => !IsGenerated && !IsOutro;

    /// <summary>
    /// Parts of the screenshot the camera visits in order (up to <see cref="MaxFocusAreas"/>), or empty to show it whole.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasFocus))]
    private List<FocusArea> _focusAreas = [];

    public const int MaxFocusAreas = 3;

    /// <summary>The single focus area of projects saved before 0.5.0; read when opening them, never written.</summary>
    [JsonPropertyName("Focus")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public FocusArea? LegacyFocus
    {
        get => null;
        set
        {
            if (value is not null && FocusAreas.Count == 0)
                FocusAreas = [value];
        }
    }

    [ObservableProperty]
    [property: JsonIgnore]
    private bool _isSelected;

    [JsonIgnore]
    public bool HasFocus => FocusAreas.Count > 0;

    [JsonIgnore]
    public Bitmap? Thumbnail { get; private set; }

    [JsonIgnore]
    public bool HasImage => Thumbnail is not null;

    /// <summary>Screenshots can be cropped; clips cannot.</summary>
    [JsonIgnore]
    public bool CanCrop => HasImage && !IsVideo;

    /// <summary>The scene shows a video clip instead of a screenshot.</summary>
    [JsonIgnore]
    public bool IsVideo => Services.VideoClips.IsVideo(ImagePath);

    /// <summary>A still image of the scene: the screenshot itself, or a frame from the start of the clip.</summary>
    [JsonIgnore]
    public string? StillPath => IsVideo ? Services.VideoClips.Poster(ImagePath!) : ImagePath;

    /// <summary>A scene with only text: no screenshot and not the closing scene.</summary>
    [JsonIgnore]
    public bool IsTextOnly => !HasImage && !IsOutro;

    partial void OnImagePathChanged(string? value)
    {
        var old = Thumbnail;
        Thumbnail = ImageLoader.LoadPreview(StillPath, 240);
        OnPropertyChanged(nameof(Thumbnail));
        OnPropertyChanged(nameof(HasImage));
        OnPropertyChanged(nameof(IsVideo));
        OnPropertyChanged(nameof(CanCrop));
        OnPropertyChanged(nameof(IsTextOnly));
        old?.Dispose();
    }
}

/// <summary>A rectangle of the screenshot, in fractions of its size (0 to 1).</summary>
public sealed record FocusArea(double X, double Y, double Width, double Height);

public static class ImageLoader
{
    /// <summary>Small copy of an image for the interface, or null if it is missing or not an image.</summary>
    public static Bitmap? LoadPreview(string? path, int width)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            return null;

        try
        {
            using var stream = File.OpenRead(path);
            return Bitmap.DecodeToWidth(stream, width);
        }
        catch
        {
            return null;
        }
    }
}
