using System.Text;
using System.Text.Json;
using LLama;
using LLama.Common;
using LLama.Sampling;

namespace Promoria.Services;

/// <summary>What the AI needs to write a video. Notes may be empty; image paths may be null for text-only scenes.</summary>
public sealed record ScriptRequest(
    string AppName, string Description, string LanguageName, IReadOnlyList<string> SceneNotes, IReadOnlyList<string?> ImagePaths);

public sealed record GeneratedScript(string Hook, IReadOnlyList<string> Captions, string Cta);

/// <summary>The AI answered, but not with the JSON it was asked for.</summary>
public sealed class BadAnswerException() : Exception("Unreadable answer");

/// <summary>
/// Writes the texts of the video with a small model that runs on the user's PC (Qwen3 4B Instruct, Apache 2.0, CPU only).
/// The model is downloaded once and kept in memory after the first use.
/// </summary>
public sealed class ScriptWriter : IDisposable
{
    private const string ModelFileName = "Qwen3-4B-Instruct-2507-Q4_K_M.gguf";
    private const string ModelUrl = "https://huggingface.co/lmstudio-community/Qwen3-4B-Instruct-2507-GGUF/resolve/main/" + ModelFileName;

    public static string ModelPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Promoria", "models", ModelFileName);

    public static bool IsModelReady => File.Exists(ModelPath);

    private ModelParams? _parameters;
    private LLamaWeights? _weights;

    public static async Task DownloadModelAsync(IProgress<double> progress, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(ModelPath)!);
        var partial = ModelPath + ".part";

        try
        {
            using var http = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("Promoria");
            using var response = await http.GetAsync(ModelUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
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

            File.Move(partial, ModelPath, overwrite: true);
        }
        catch
        {
            // shortcut: a canceled or failed download starts again from zero; resume with Range requests if users complain.
            try { File.Delete(partial); } catch { /* best effort */ }
            throw;
        }
    }

    public Task<GeneratedScript> WriteAsync(ScriptRequest request, CancellationToken cancellationToken) =>
        Task.Run(async () =>
        {
            if (_weights is null)
            {
                _parameters = new ModelParams(ModelPath) { ContextSize = 4096, GpuLayerCount = 0 };
                _weights = LLamaWeights.LoadFromFile(_parameters);
            }

            var executor = new StatelessExecutor(_weights, _parameters!);
            var inference = new InferenceParams
            {
                MaxTokens = 700,
                AntiPrompts = ["<|im_end|>"],
                SamplingPipeline = new DefaultSamplingPipeline { Temperature = 0.8f },
            };

            var answer = new StringBuilder();
            await foreach (var piece in executor.InferAsync(BuildPrompt(request), inference, cancellationToken))
                answer.Append(piece);

            return Parse(answer.ToString(), request.SceneNotes.Count);
        }, cancellationToken);

    internal const string SystemPrompt =
        "You write the on-screen texts of short vertical promo videos (TikTok, Reels, Shorts) for desktop apps. "
        + "The texts are punchy, concrete and easy to read in two seconds. You answer with JSON only.";

    internal static string Intro(ScriptRequest request)
    {
        var name = string.IsNullOrWhiteSpace(request.AppName) ? "(no name)" : request.AppName;
        var description = string.IsNullOrWhiteSpace(request.Description) ? "(no description)" : request.Description;
        return $"App name: {name}\nWhat the app does: {description}\nWrite everything in {request.LanguageName}.\n\nThe video shows these screens, in this order:\n";
    }

    internal static string Rules(int sceneCount) => $$"""

        Write:
        - "hook": an opening line that makes people stop scrolling (at most 7 words).
        - "captions": exactly {{sceneCount}} captions, one per screen, in the same order (at most 8 words each). Each caption must match what its screen shows.
        - "cta": a closing line that invites people to get the app (at most 7 words).
        No emojis, no hashtags, no quotes inside the texts.

        Answer with exactly this JSON and nothing else:
        {"hook": "...", "captions": ["..."], "cta": "..."}
        """;

    /// <summary>Qwen chat format. The local model cannot see the screenshots, so it only gets the notes.</summary>
    private static string BuildPrompt(ScriptRequest request)
    {
        var scenes = new StringBuilder();
        for (var i = 0; i < request.SceneNotes.Count; i++)
        {
            var note = string.IsNullOrWhiteSpace(request.SceneNotes[i]) ? "A screen of the app" : request.SceneNotes[i];
            scenes.Append(i + 1).Append(". ").AppendLine(note);
        }

        return "<|im_start|>system\n" + SystemPrompt + "<|im_end|>\n"
            + "<|im_start|>user\n" + Intro(request) + scenes + Rules(request.SceneNotes.Count) + "<|im_end|>\n"
            + "<|im_start|>assistant\n";
    }

    internal static GeneratedScript Parse(string answer, int sceneCount)
    {
        var start = answer.IndexOf('{');
        var end = answer.LastIndexOf('}');
        if (start < 0 || end <= start)
            throw new BadAnswerException();

        try
        {
            using var json = JsonDocument.Parse(answer[start..(end + 1)]);
            var root = json.RootElement;
            var hook = root.GetProperty("hook").GetString() ?? "";
            var cta = root.GetProperty("cta").GetString() ?? "";
            var captions = root.GetProperty("captions").EnumerateArray().Select(c => c.GetString() ?? "").ToList();

            // A small model sometimes writes one caption too many or too few: never shift scenes around because of it.
            while (captions.Count < sceneCount)
                captions.Add("");

            return new GeneratedScript(hook.Trim(), captions.Take(sceneCount).Select(c => c.Trim()).ToList(), cta.Trim());
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            throw new BadAnswerException();
        }
    }

    public void Dispose() => _weights?.Dispose();
}
