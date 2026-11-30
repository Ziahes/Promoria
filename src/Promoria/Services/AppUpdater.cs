using System.Diagnostics;
using System.IO.Compression;
using Microsoft.Win32;

namespace Promoria.Services;

/// <summary>How Promoria is installed on this computer.</summary>
public enum InstallKind
{
    /// <summary>Can't update itself (another system or a development build).</summary>
    Unsupported,
    /// <summary>Installed with the installer, for the current user.</summary>
    InstalledForUser,
    /// <summary>Installed with the installer, for all users.</summary>
    InstalledForAll,
    /// <summary>Portable folder (Promoria.exe plus ffmpeg.exe and the runtimes folder).</summary>
    Portable,
}

/// <summary>Downloads and installs new versions of Promoria.</summary>
public static class AppUpdater
{
    // Must match AppId in installer/promoria.iss.
    private const string UninstallKey =
        @"Software\Microsoft\Windows\CurrentVersion\Uninstall\{73965B8B-8B90-44E1-98D8-02F488EC3E7C}_is1";

    private const string ExeName = "Promoria.exe";

    /// <summary>The new version waits for the old one to close.</summary>
    public const string WaitPidArgument = "--wait-pid=";

    /// <summary>Portable update: the extracted new version copies itself over this folder.</summary>
    public const string ApplyUpdateArgument = "--apply-update=";

    private static string UpdateFolder => Path.Combine(Path.GetTempPath(), "Promoria-update");

    public static InstallKind DetectInstallKind()
    {
        if (!OperatingSystem.IsWindows() || Environment.ProcessPath is not { } exe)
            return InstallKind.Unsupported;

        // With "dotnet run" or Visual Studio, Promoria.dll sits next to the executable: leave it alone.
        if (File.Exists(Path.Combine(AppContext.BaseDirectory, "Promoria.dll")))
            return InstallKind.Unsupported;

        var folder = Path.GetDirectoryName(exe) ?? string.Empty;
        if (SameFolder(InstallLocation(RegistryHive.CurrentUser), folder))
            return InstallKind.InstalledForUser;
        if (SameFolder(InstallLocation(RegistryHive.LocalMachine), folder))
            return InstallKind.InstalledForAll;

        return InstallKind.Portable;
    }

    private static string? InstallLocation(RegistryHive hive)
    {
        if (!OperatingSystem.IsWindows())
            return null;

        try
        {
            using var root = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64);
            using var key = root.OpenSubKey(UninstallKey);
            return key?.GetValue("InstallLocation") as string;
        }
        catch
        {
            return null;
        }
    }

    private static bool SameFolder(string? a, string b) =>
        !string.IsNullOrWhiteSpace(a)
        && string.Equals(Path.GetFullPath(a).TrimEnd('\\', '/'), Path.GetFullPath(b).TrimEnd('\\', '/'),
            StringComparison.OrdinalIgnoreCase);

    /// <summary>The file to download for this kind of install.</summary>
    public static UpdateAsset? AssetFor(UpdateInfo update, InstallKind kind) => kind switch
    {
        InstallKind.InstalledForUser or InstallKind.InstalledForAll => update.Installer,
        InstallKind.Portable => update.Portable,
        _ => null,
    };

    /// <summary>Where the download is saved.</summary>
    public static string DownloadPathFor(UpdateAsset asset)
    {
        Directory.CreateDirectory(UpdateFolder);
        return Path.Combine(UpdateFolder, asset.Name);
    }

    /// <summary>Downloads a file, reporting progress from 0 to 1.</summary>
    public static async Task DownloadAsync(HttpClient http, UpdateAsset asset, string destination,
        IProgress<double> progress, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, asset.Url);
        request.Headers.UserAgent.ParseAdd("Promoria");

        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();

        var total = response.Content.Headers.ContentLength ?? asset.Size;
        var temp = destination + ".part";
        try
        {
            await using (var source = await response.Content.ReadAsStreamAsync(ct))
            await using (var target = File.Create(temp))
            {
                var buffer = new byte[81920];
                long received = 0;
                int read;
                while ((read = await source.ReadAsync(buffer, ct)) > 0)
                {
                    await target.WriteAsync(buffer.AsMemory(0, read), ct);
                    received += read;
                    if (total > 0)
                        progress.Report((double)received / total);
                }
            }

            File.Move(temp, destination, overwrite: true);
        }
        catch
        {
            TryDeleteFile(temp);
            throw;
        }
    }

    /// <summary>
    /// Gets the new version ready and starts it. Promoria must close right after.
    /// </summary>
    public static void Launch(string downloaded, InstallKind kind)
    {
        var pid = Environment.ProcessId;

        if (kind == InstallKind.Portable)
        {
            var appFolder = Path.GetDirectoryName(Environment.ProcessPath!)!;
            EnsureWritable(appFolder);

            // Unzip next to the download; the new Promoria.exe then copies itself over this folder.
            var extracted = Path.Combine(UpdateFolder, "files");
            TryDeleteFolder(extracted);
            ZipFile.ExtractToDirectory(downloaded, extracted, overwriteFiles: true);
            TryDeleteFile(downloaded);

            var newExe = Directory.EnumerateFiles(extracted, ExeName, SearchOption.AllDirectories).FirstOrDefault()
                         ?? throw new FileNotFoundException(ExeName + " not found in the update.");

            var start = new ProcessStartInfo(newExe) { UseShellExecute = false };
            start.ArgumentList.Add(ApplyUpdateArgument + appFolder);
            start.ArgumentList.Add(WaitPidArgument + pid);
            Process.Start(start);
            return;
        }

        // Silent install in the same scope (user or all users); the installer reopens Promoria.
        var scope = kind == InstallKind.InstalledForAll ? "/ALLUSERS" : "/CURRENTUSER";
        Process.Start(new ProcessStartInfo(downloaded, $"/SILENT /SUPPRESSMSGBOXES /NORESTART /SP- {scope}")
        {
            UseShellExecute = true,
        });
    }

    /// <summary>
    /// Runs inside the extracted new version: waits for the old Promoria to close, copies the new
    /// files over its folder and starts it again. Returns false when this is not an update run.
    /// </summary>
    public static bool TryApplyPortableUpdate(string[] args)
    {
        var arg = args.FirstOrDefault(a => a.StartsWith(ApplyUpdateArgument, StringComparison.Ordinal));
        if (arg is null)
            return false;

        var target = arg[ApplyUpdateArgument.Length..].Trim('"');
        WaitForPreviousInstance(args);

        var source = Path.GetDirectoryName(Environment.ProcessPath!)!;
        try
        {
            foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
            {
                var destination = Path.Combine(target, Path.GetRelativePath(source, file));
                Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                CopyWithRetry(file, destination);
            }
        }
        catch
        {
            // Whatever was copied stays; the app below still opens.
        }

        var start = new ProcessStartInfo(Path.Combine(target, ExeName)) { UseShellExecute = false };
        start.ArgumentList.Add(WaitPidArgument + Environment.ProcessId);
        try
        {
            Process.Start(start);
        }
        catch
        {
            // Nothing else to do from here.
        }

        return true;
    }

    private static void CopyWithRetry(string source, string destination)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                File.Copy(source, destination, overwrite: true);
                return;
            }
            catch (IOException) when (attempt < 10)
            {
                Thread.Sleep(500);
            }
            catch (UnauthorizedAccessException) when (attempt < 10)
            {
                Thread.Sleep(500);
            }
        }
    }

    private static void EnsureWritable(string folder)
    {
        var probe = Path.Combine(folder, ".promoria-write-test");
        File.WriteAllText(probe, string.Empty);
        File.Delete(probe);
    }

    /// <summary>Removes what an earlier update left in the temp folder.</summary>
    public static void CleanupPreviousVersion()
    {
        var running = Path.GetDirectoryName(Environment.ProcessPath ?? string.Empty) ?? string.Empty;
        if (running.StartsWith(UpdateFolder, StringComparison.OrdinalIgnoreCase))
            return;

        TryDeleteFolder(UpdateFolder);
    }

    /// <summary>If the previous version started this one, waits (up to 30 s) for it to close.</summary>
    public static void WaitForPreviousInstance(string[] args)
    {
        var arg = args.FirstOrDefault(a => a.StartsWith(WaitPidArgument, StringComparison.Ordinal));
        if (arg is null || !int.TryParse(arg[WaitPidArgument.Length..], out var pid))
            return;

        try
        {
            using var previous = Process.GetProcessById(pid);
            previous.WaitForExit(TimeSpan.FromSeconds(30));
        }
        catch
        {
            // It had already closed.
        }
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch
        {
            // Still in use: it goes next time.
        }
    }

    private static void TryDeleteFolder(string path)
    {
        try
        {
            if (Directory.Exists(path))
                Directory.Delete(path, recursive: true);
        }
        catch
        {
            // Still in use: it goes next time.
        }
    }
}
