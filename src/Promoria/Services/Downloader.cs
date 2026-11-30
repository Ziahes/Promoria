namespace Promoria.Services;

/// <summary>Downloads the big files Promoria needs once (AI models), with progress and cancel.</summary>
public static class Downloader
{
    /// <summary>Downloads to a .part file and renames it only when complete, so a cut download is never used.</summary>
    public static async Task DownloadAsync(string url, string path, IProgress<double> progress, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var partial = path + ".part";

        try
        {
            using var http = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("Promoria");
            using var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            response.EnsureSuccessStatusCode();
            var total = response.Content.Headers.ContentLength;

            await using (var input = await response.Content.ReadAsStreamAsync(cancellationToken))
            await using (var output = File.Create(partial))
            {
                var buffer = new byte[1 << 20];
                long received = 0;
                int read;
                while ((read = await input.ReadAsync(buffer, cancellationToken)) > 0)
                {
                    await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
                    received += read;
                    if (total > 0)
                        progress.Report(received * 100.0 / total.Value);
                }
            }

            if (total > 0 && new FileInfo(partial).Length != total)
                throw new IOException("The download was cut off.");

            File.Move(partial, path, overwrite: true);
        }
        catch
        {
            // shortcut: a canceled or failed download starts again from zero; resume with Range requests if users complain.
            try { File.Delete(partial); } catch { /* best effort */ }
            throw;
        }
    }
}
