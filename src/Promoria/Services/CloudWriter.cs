using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using SkiaSharp;

namespace Promoria.Services;

/// <summary>A cloud AI service the user can write the texts with, using their own API key.</summary>
public sealed record AiProvider(string Id, string Name, string DefaultModel, string KeyPage)
{
    public const string LocalId = "local";

    public bool IsCloud => Id != LocalId;

    public override string ToString() => Name;

    public static IReadOnlyList<AiProvider> All { get; } =
    [
        new(LocalId, "Promoria (local)", "Qwen3 4B", ""),
        new("openai", "OpenAI", "gpt-5-mini", "https://platform.openai.com/api-keys"),
        new("gemini", "Google Gemini", "gemini-3.7-flash", "https://aistudio.google.com/apikey"),
        new("claude", "Claude (Anthropic)", "claude-haiku-5-5", "https://console.anthropic.com/settings/keys"),
    ];

    public static AiProvider FromId(string? id) => All.FirstOrDefault(p => p.Id == id) ?? All[0];
}

/// <summary>
/// Writes the texts with OpenAI, Gemini or Claude. Unlike the local model, these can see the screenshots.
/// </summary>
public static class CloudWriter
{
    private const int MaxImageSide = 1280;

    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromMinutes(2) };

    public static async Task<GeneratedScript> WriteAsync(
        AiProvider provider, string apiKey, string model, ScriptRequest request, CancellationToken cancellationToken)
    {
        // Images are prepared off the UI thread: decoding and resizing large screenshots takes a moment.
        var parts = await Task.Run(() => BuildParts(request), cancellationToken);

        using var message = provider.Id switch
        {
            "openai" => OpenAiRequest(apiKey, model, parts),
            "gemini" => GeminiRequest(apiKey, model, parts),
            "claude" => ClaudeRequest(apiKey, model, parts),
            _ => throw new ArgumentException("Unknown provider", nameof(provider)),
        };

        using var response = await Http.SendAsync(message, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(ErrorMessage(body) ?? $"{(int)response.StatusCode} {response.ReasonPhrase}");

        return ScriptWriter.Parse(AnswerText(provider.Id, body), request.SceneNotes.Count);
    }

    /// <summary>The prompt as a list of text and image pieces: each screenshot follows its own label.</summary>
    private static List<Part> BuildParts(ScriptRequest request)
    {
        var parts = new List<Part> { Part.FromText(ScriptWriter.Intro(request)) };

        for (var i = 0; i < request.SceneNotes.Count; i++)
        {
            var label = $"Screen {i + 1}";
            if (!string.IsNullOrWhiteSpace(request.SceneNotes[i]))
                label += $" — {request.SceneNotes[i]}";

            var image = EncodeImage(request.ImagePaths[i]);
            parts.Add(Part.FromText(image is null ? label + " (text only, no screenshot)" : label + ":"));
            if (image is not null)
                parts.Add(Part.FromImage(image));
        }

        parts.Add(Part.FromText(ScriptWriter.Rules(request.SceneNotes.Count)));
        return parts;
    }

    private static HttpRequestMessage OpenAiRequest(string apiKey, string model, List<Part> parts)
    {
        var content = new JsonArray();
        foreach (var part in parts)
        {
            content.Add(part.Image is null
                ? new JsonObject { ["type"] = "text", ["text"] = part.Text }
                : new JsonObject { ["type"] = "image_url", ["image_url"] = new JsonObject { ["url"] = "data:image/jpeg;base64," + part.Image } });
        }

        var body = new JsonObject
        {
            ["model"] = model,
            ["response_format"] = new JsonObject { ["type"] = "json_object" },
            ["messages"] = new JsonArray
            {
                new JsonObject { ["role"] = "system", ["content"] = ScriptWriter.SystemPrompt },
                new JsonObject { ["role"] = "user", ["content"] = content },
            },
        };

        var message = Post("https://api.openai.com/v1/chat/completions", body);
        message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        return message;
    }

    private static HttpRequestMessage GeminiRequest(string apiKey, string model, List<Part> parts)
    {
        var content = new JsonArray();
        foreach (var part in parts)
        {
            content.Add(part.Image is null
                ? new JsonObject { ["text"] = part.Text }
                : new JsonObject { ["inline_data"] = new JsonObject { ["mime_type"] = "image/jpeg", ["data"] = part.Image } });
        }

        var body = new JsonObject
        {
            ["system_instruction"] = new JsonObject { ["parts"] = new JsonArray { new JsonObject { ["text"] = ScriptWriter.SystemPrompt } } },
            ["contents"] = new JsonArray { new JsonObject { ["role"] = "user", ["parts"] = content } },
            ["generationConfig"] = new JsonObject { ["responseMimeType"] = "application/json" },
        };

        var message = Post($"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(model)}:generateContent", body);
        message.Headers.Add("x-goog-api-key", apiKey);
        return message;
    }

    private static HttpRequestMessage ClaudeRequest(string apiKey, string model, List<Part> parts)
    {
        var content = new JsonArray();
        foreach (var part in parts)
        {
            content.Add(part.Image is null
                ? new JsonObject { ["type"] = "text", ["text"] = part.Text }
                : new JsonObject
                {
                    ["type"] = "image",
                    ["source"] = new JsonObject { ["type"] = "base64", ["media_type"] = "image/jpeg", ["data"] = part.Image },
                });
        }

        var body = new JsonObject
        {
            ["model"] = model,
            ["max_tokens"] = 1024,
            ["system"] = ScriptWriter.SystemPrompt,
            ["messages"] = new JsonArray { new JsonObject { ["role"] = "user", ["content"] = content } },
        };

        var message = Post("https://api.anthropic.com/v1/messages", body);
        message.Headers.Add("x-api-key", apiKey);
        message.Headers.Add("anthropic-version", "2023-06-01");
        return message;
    }

    private static HttpRequestMessage Post(string url, JsonObject body) => new(HttpMethod.Post, url)
    {
        Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json"),
    };

    /// <summary>The model's text inside each service's answer format.</summary>
    private static string AnswerText(string providerId, string body)
    {
        try
        {
            var root = JsonNode.Parse(body);
            return providerId switch
            {
                "openai" => root?["choices"]?[0]?["message"]?["content"]?.GetValue<string>() ?? "",
                "gemini" => string.Concat(root?["candidates"]?[0]?["content"]?["parts"]?.AsArray()
                    .Select(p => p?["text"]?.GetValue<string>()) ?? []),
                _ => string.Concat(root?["content"]?.AsArray()
                    .Where(c => c?["type"]?.GetValue<string>() == "text")
                    .Select(c => c?["text"]?.GetValue<string>()) ?? []),
            };
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException)
        {
            throw new BadAnswerException();
        }
    }

    /// <summary>All three services put a readable reason in error.message.</summary>
    private static string? ErrorMessage(string body)
    {
        try
        {
            return JsonNode.Parse(body)?["error"]?["message"]?.GetValue<string>();
        }
        catch
        {
            return null;
        }
    }

    /// <summary>The screenshot as a JPEG in base64, no larger than needed, or null if there is none.</summary>
    private static string? EncodeImage(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            return null;

        try
        {
            using var original = SKBitmap.Decode(path);
            if (original is null)
                return null;

            var scale = Math.Min(1f, (float)MaxImageSide / Math.Max(original.Width, original.Height));
            using var resized = scale < 1
                ? original.Resize(new SKImageInfo((int)(original.Width * scale), (int)(original.Height * scale)), SKFilterQuality.High)
                : null;
            using var image = SKImage.FromBitmap(resized ?? original);
            using var data = image.Encode(SKEncodedImageFormat.Jpeg, 85);
            return Convert.ToBase64String(data.Span);
        }
        catch
        {
            return null;
        }
    }

    private sealed record Part(string? Text, string? Image)
    {
        public static Part FromText(string text) => new(text, null);
        public static Part FromImage(string base64) => new(null, base64);
    }
}
