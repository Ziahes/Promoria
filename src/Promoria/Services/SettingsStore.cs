using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Promoria.Services;

public sealed class AppSettings
{
    /// <summary>Interface language code ("en" or "es"). Null means follow the system language.</summary>
    public string? Language { get; set; }

    /// <summary>Who writes the texts: "local" or a cloud service id (see <see cref="AiProvider"/>).</summary>
    public string? AiProvider { get; set; }

    /// <summary>API key per cloud service, encrypted for the current Windows user.</summary>
    public Dictionary<string, string> ApiKeys { get; set; } = [];

    /// <summary>Model chosen per cloud service. Missing means the service's default.</summary>
    public Dictionary<string, string> ApiModels { get; set; } = [];

    /// <summary>Export with the graphics card's encoder when the PC has one that works.</summary>
    public bool UseGraphicsCard { get; set; } = true;
}

/// <summary>
/// Saves user settings to %AppData%\Promoria\settings.json.
/// </summary>
public static class SettingsStore
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Promoria", "settings.json");

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath)) ?? new AppSettings();
        }
        catch
        {
            // A damaged settings file should never stop the app from opening.
        }

        return new AppSettings();
    }

    /// <summary>Encrypts a secret so only this Windows user on this PC can read it back.</summary>
    public static string Protect(string secret) => OperatingSystem.IsWindows()
        ? Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(secret), null, DataProtectionScope.CurrentUser))
        : "";

    public static string Unprotect(string? protectedSecret)
    {
        if (string.IsNullOrEmpty(protectedSecret) || !OperatingSystem.IsWindows())
            return "";

        try
        {
            return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(protectedSecret), null, DataProtectionScope.CurrentUser));
        }
        catch
        {
            // Settings copied from another PC or user: the key has to be entered again.
            return "";
        }
    }

    public static void Save(AppSettings settings)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(settings, JsonOptions));
        }
        catch
        {
            // Losing a setting is not worth crashing over.
        }
    }
}
