using System.Text.Json;
using Promoria.Models;

namespace Promoria.Services;

/// <summary>
/// The look and sound of an app's videos, saved once so the next video of the same app starts with it:
/// name, logo, colour, link, description, language, format, style, effects, music and voice. Scenes are not kept.
/// </summary>
public sealed class BrandTemplate
{
    public string Name { get; set; } = "";
    public string AppName { get; set; } = "";
    public string? LogoPath { get; set; }
    public string AccentColor { get; set; } = PromoProject.DefaultAccent;
    public string Link { get; set; } = "";
    public string Description { get; set; } = "";
    public string? VideoLanguage { get; set; }
    public string Format { get; set; } = VideoFormat.Vertical.Id;
    public List<string> ExtraFormats { get; set; } = [];
    public string Style { get; set; } = VideoStyles.Modern;
    public string Transition { get; set; } = Transitions.Fade;
    public string TextAnimation { get; set; } = TextAnimations.Rise;
    public bool DeviceFrame { get; set; }
    public bool Highlight { get; set; }
    public bool Cursor { get; set; }
    public bool Intro { get; set; }
    public string Background { get; set; } = Backgrounds.Still;
    public int Fps { get; set; } = 30;
    public string MusicSource { get; set; } = MusicSources.Generated;
    public string MusicStyle { get; set; } = MusicStyles.Energy;
    public int MusicSeed { get; set; }
    public string? MusicPath { get; set; }
    public double MusicVolume { get; set; } = 100;
    public bool VoiceEnabled { get; set; }
    public string VoiceName { get; set; } = "";
    public double VoiceVolume { get; set; } = 100;

    public override string ToString() => Name;

    public static BrandTemplate From(PromoProject project, string name) => new()
    {
        Name = name,
        AppName = project.AppName,
        LogoPath = project.LogoPath,
        AccentColor = project.AccentColor,
        Link = project.Link,
        Description = project.Description,
        VideoLanguage = project.VideoLanguage,
        Format = project.Format,
        ExtraFormats = [.. project.ExtraFormats],
        Style = project.Style,
        Transition = project.Transition,
        TextAnimation = project.TextAnimation,
        DeviceFrame = project.DeviceFrame,
        Highlight = project.Highlight,
        Cursor = project.Cursor,
        Intro = project.Intro,
        Background = project.Background,
        Fps = project.Fps,
        MusicSource = project.MusicSource,
        MusicStyle = project.MusicStyle,
        MusicSeed = project.MusicSeed,
        MusicPath = project.MusicPath,
        MusicVolume = project.MusicVolume,
        VoiceEnabled = project.VoiceEnabled,
        VoiceName = project.VoiceName,
        VoiceVolume = project.VoiceVolume,
    };

    public void ApplyTo(PromoProject project)
    {
        project.AppName = AppName;
        project.LogoPath = LogoPath;
        project.AccentColor = AccentColor;
        project.Link = Link;
        project.Description = Description;
        project.VideoLanguage = VideoLanguage;
        project.Format = Format;
        project.ExtraFormats = [.. ExtraFormats];
        project.Style = Style;
        project.Transition = Transition;
        project.TextAnimation = TextAnimation;
        project.DeviceFrame = DeviceFrame;
        project.Highlight = Highlight;
        project.Cursor = Cursor;
        project.Intro = Intro;
        project.Background = Background;
        project.Fps = Fps;
        project.MusicSource = MusicSource;
        project.MusicStyle = MusicStyle;
        project.MusicSeed = MusicSeed;
        project.MusicPath = MusicPath;
        project.MusicVolume = MusicVolume;
        project.VoiceEnabled = VoiceEnabled;
        project.VoiceName = VoiceName;
        project.VoiceVolume = VoiceVolume;
    }
}

/// <summary>Saves the brand templates to %AppData%\Promoria\templates.json.</summary>
public static class TemplateStore
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Promoria", "templates.json");

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static List<BrandTemplate> Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<List<BrandTemplate>>(File.ReadAllText(FilePath)) ?? [];
        }
        catch
        {
            // A damaged file should never stop the app from opening.
        }

        return [];
    }

    public static void Save(IEnumerable<BrandTemplate> templates)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(templates.ToList(), JsonOptions));
    }
}
