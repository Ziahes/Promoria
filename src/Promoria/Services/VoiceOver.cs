using System.Text;
using System.Text.Json.Nodes;
using KokoroSharp;
using KokoroSharp.Core;
using NAudio.Wave;

namespace Promoria.Services;

/// <summary>A voice the user can pick: a local Kokoro voice, or a Gemini voice that uses their API key.</summary>
public sealed record VoiceChoice(string Id, string Label, bool IsCloud);

/// <summary>
/// Reads the scenes' texts aloud with natural voices: Kokoro, which runs on the PC after a one-time download,
/// or Gemini with the user's own key. The result is one track where each text starts shortly after its scene.
/// </summary>
public static class VoiceOver
{
    public const string GeminiPrefix = "gemini:";

    private const int SampleRate = 24000;
    private const int BytesPerSample = 2;

    /// <summary>Silence before the voice starts in each scene, so it does not talk over the transition.</summary>
    private const double Lead = 0.35;

    /// <summary>Silence kept after the voice before the next scene.</summary>
    private const double Tail = 0.45;

    private const string KokoroUrl = "https://github.com/Lyrcaxis/KokoroSharpBinaries/releases/download/v2.0.0/kokoro.onnx";
    private const string GeminiModel = "gemini-3.1-flash-tts-preview";

    private static readonly string[] GeminiVoices = ["Kore", "Puck", "Charon", "Aoede", "Fenrir", "Leda", "Orus", "Zephyr"];
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromMinutes(2) };
    private static readonly SemaphoreSlim KokoroLock = new(1, 1);
    private static KokoroWavSynthesizer? _kokoro;
    private static WaveOutEvent? _player;

    // Each text is spoken once per voice: playing the preview again or exporting reuses it.
    private static readonly Dictionary<(string Voice, string Text), byte[]> Cache = [];

    public static string KokoroModelPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Promoria", "models", "kokoro.onnx");

    public static bool IsKokoroReady => File.Exists(KokoroModelPath);

    private static string VoicesFolder => Path.Combine(AppContext.BaseDirectory, "voices");

    public static Task DownloadKokoroAsync(IProgress<double> progress, CancellationToken cancellationToken) =>
        Downloader.DownloadAsync(KokoroUrl, KokoroModelPath, progress, cancellationToken);

    /// <summary>Voices for the video's language: Kokoro's, then Gemini's when there is a key for it.</summary>
    public static List<VoiceChoice> Voices(string language, bool withGemini)
    {
        // Kokoro voice files are named like "ef_dora": language, gender, name.
        var prefixes = language == "es" ? "e" : "ab";
        var voices = new List<VoiceChoice>();

        if (Directory.Exists(VoicesFolder))
        {
            voices.AddRange(Directory.GetFiles(VoicesFolder, "*.npy")
                .Select(Path.GetFileNameWithoutExtension)
                .OfType<string>()
                .Where(n => n.Length > 3 && prefixes.Contains(n[0]))
                .OrderBy(n => n[0]).ThenBy(n => n[1]).ThenBy(n => n)
                .Select(n => new VoiceChoice(n, KokoroLabel(n), false)));
        }

        if (withGemini)
            voices.AddRange(GeminiVoices.Select(v => new VoiceChoice(GeminiPrefix + v, $"{v} · Gemini", true)));

        return voices;
    }

    private static string KokoroLabel(string name)
    {
        var gender = name[1] == 'f' ? "♀" : "♂";
        var accent = name[0] switch { 'a' => "US", 'b' => "UK", _ => "ES" };
        return $"{char.ToUpperInvariant(name[3])}{name[4..]} {gender} · {accent}";
    }

    /// <summary>Speaks a sample through the speakers, so the user can hear the voice before exporting.</summary>
    public static async Task PreviewAsync(string text, string voiceId, string? geminiKey, CancellationToken cancellationToken) =>
        Play(await SpeakAsync(text, voiceId, geminiKey, cancellationToken));

    /// <summary>Plays a track made by <see cref="BuildTrackAsync"/> (or one clip) through the speakers.</summary>
    public static void Play(byte[] pcm) => Play(pcm, SampleRate, 1);

    /// <summary>Plays any 16-bit PCM, such as the music mixed with the voice.</summary>
    public static void Play(byte[] pcm, int sampleRate, int channels)
    {
        Stop();
        _player = new WaveOutEvent();
        _player.Init(new RawSourceWaveStream(new MemoryStream(pcm), new WaveFormat(sampleRate, 16, channels)));
        _player.Play();
    }

    public static void Stop()
    {
        _player?.Stop();
        _player?.Dispose();
        _player = null;
    }

    /// <summary>Records the voice track like <see cref="BuildTrackAsync"/> and also saves it as a WAV file for FFmpeg.</summary>
    public static async Task<(VideoContent Video, byte[] Track)> RecordAsync(
        VideoContent video, string voiceId, string? geminiKey, string wavPath, CancellationToken cancellationToken)
    {
        var (adjusted, track) = await BuildTrackAsync(video, voiceId, geminiKey, cancellationToken);
        WriteWav(wavPath, track);
        return (adjusted, track);
    }

    /// <summary>
    /// Speaks every scene's text. Scenes whose text takes longer to say than they last get longer, so the returned
    /// video may be longer than the original. The track is 16-bit mono PCM at 24 kHz, as long as the whole video.
    /// </summary>
    public static async Task<(VideoContent Video, byte[] Track)> BuildTrackAsync(
        VideoContent video, string voiceId, string? geminiKey, CancellationToken cancellationToken)
    {
        var clips = new List<byte[]>();
        var scenes = new List<SceneContent>();
        foreach (var scene in video.Scenes)
        {
            byte[] clip = string.IsNullOrWhiteSpace(scene.Text) ? [] : await SpeakAsync(scene.Text, voiceId, geminiKey, cancellationToken);
            clips.Add(clip);

            var spoken = clip.Length / (double)(SampleRate * BytesPerSample);
            var needed = spoken > 0 ? Lead + spoken + Tail : 0;
            scenes.Add(scene with { Duration = Math.Max(scene.Duration, needed) });
        }

        // One track for the whole video: silence, with each clip placed where its scene starts.
        var total = scenes.Sum(s => s.Duration);
        var track = new byte[(int)(total * SampleRate) * BytesPerSample];
        var start = 0.0;
        for (var i = 0; i < scenes.Count; i++)
        {
            var offset = (int)((start + Lead) * SampleRate) * BytesPerSample;
            var length = Math.Min(clips[i].Length, track.Length - offset);
            if (length > 0)
                Buffer.BlockCopy(clips[i], 0, track, offset, length);
            start += scenes[i].Duration;
        }

        return (video with { Scenes = scenes }, track);
    }

    /// <summary>16-bit mono PCM at 24 kHz, the format both Kokoro and Gemini produce.</summary>
    private static async Task<byte[]> SpeakAsync(string text, string voiceId, string? geminiKey, CancellationToken cancellationToken)
    {
        text = text.Replace('\n', ' ').Trim();
        lock (Cache)
        {
            if (Cache.TryGetValue((voiceId, text), out var cached))
                return cached;
        }

        var clip = voiceId.StartsWith(GeminiPrefix, StringComparison.Ordinal)
            ? await SpeakGeminiAsync(text, voiceId[GeminiPrefix.Length..], geminiKey ?? "", cancellationToken)
            : await SpeakKokoroAsync(text, voiceId, cancellationToken);

        lock (Cache)
            Cache[(voiceId, text)] = clip;
        return clip;
    }

    private static async Task<byte[]> SpeakKokoroAsync(string text, string voiceId, CancellationToken cancellationToken)
    {
        await KokoroLock.WaitAsync(cancellationToken);
        try
        {
            return await Task.Run(() =>
            {
                if (_kokoro is null)
                {
                    KokoroVoiceManager.LoadVoicesFromPath(VoicesFolder);
                    _kokoro = KokoroWavSynthesizer.LoadModel(KokoroModelPath);
                }

                return _kokoro.Synthesize(text, KokoroVoiceManager.GetVoice(voiceId));
            }, cancellationToken);
        }
        finally
        {
            KokoroLock.Release();
        }
    }

    private static async Task<byte[]> SpeakGeminiAsync(string text, string voice, string apiKey, CancellationToken cancellationToken)
    {
        var body = new JsonObject
        {
            // Gemini follows a short style note before the text.
            ["contents"] = new JsonArray { new JsonObject { ["parts"] = new JsonArray { new JsonObject
            {
                ["text"] = "Say it as an upbeat, confident promo voice-over: " + text,
            } } } },
            ["generationConfig"] = new JsonObject
            {
                ["responseModalities"] = new JsonArray { "AUDIO" },
                ["speechConfig"] = new JsonObject
                {
                    ["voiceConfig"] = new JsonObject { ["prebuiltVoiceConfig"] = new JsonObject { ["voiceName"] = voice } },
                },
            },
        };

        using var request = new HttpRequestMessage(HttpMethod.Post,
            $"https://generativelanguage.googleapis.com/v1beta/models/{GeminiModel}:generateContent")
        {
            Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json"),
        };
        request.Headers.Add("x-goog-api-key", apiKey);

        using var response = await Http.SendAsync(request, cancellationToken);
        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        var root = JsonNode.Parse(json);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(root?["error"]?["message"]?.GetValue<string>() ?? $"Gemini {(int)response.StatusCode}");

        var data = root?["candidates"]?[0]?["content"]?["parts"]?[0]?["inlineData"]?["data"]?.GetValue<string>()
                   ?? throw new InvalidOperationException("Gemini returned no audio.");
        return Convert.FromBase64String(data);
    }

    private static void WriteWav(string path, byte[] pcm)
    {
        using var writer = new BinaryWriter(File.Create(path));
        writer.Write("RIFF"u8);
        writer.Write(36 + pcm.Length);
        writer.Write("WAVE"u8);
        writer.Write("fmt "u8);
        writer.Write(16);
        writer.Write((short)1); // PCM
        writer.Write((short)1); // mono
        writer.Write(SampleRate);
        writer.Write(SampleRate * BytesPerSample);
        writer.Write((short)BytesPerSample);
        writer.Write((short)(BytesPerSample * 8));
        writer.Write("data"u8);
        writer.Write(pcm.Length);
        writer.Write(pcm);
    }
}
