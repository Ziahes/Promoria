using Avalonia;
using Promoria.Services;

namespace Promoria;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        // Portable update: this copy of the new version installs itself and closes.
        if (AppUpdater.TryApplyPortableUpdate(args))
            return;

        // After an update: wait for the previous version to close and clean up what it left.
        AppUpdater.WaitForPreviousInstance(args);
        AppUpdater.CleanupPreviousVersion();

        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
}
