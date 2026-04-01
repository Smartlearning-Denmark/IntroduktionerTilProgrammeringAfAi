using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace GeminiSong.Services;

public class GeminiLyriaClient
{
    private readonly HttpClient _httpClient;
    private readonly GeminiSettings _settings;
    private readonly ILogger<GeminiLyriaClient> _logger;

    public GeminiLyriaClient(HttpClient httpClient, IOptions<GeminiSettings> settings, ILogger<GeminiLyriaClient> logger)
    {
        _httpClient = httpClient;
        _settings = settings.Value;
        _logger = logger;
        _httpClient.DefaultRequestHeaders.TryAddWithoutValidation("x-goog-api-key", _settings.ApiKey);
    }

    public void ConfigureTimeout(TimeSpan timeout) => _httpClient.Timeout = timeout;

    /// <summary>Returns (audio bytes, mime type, text parts joined).</summary>
    public async Task<(byte[] Audio, string MimeType, string? TextNotes)> GenerateMusicAsync(string modelId, string prompt, CancellationToken ct)
    {
        var url = $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(modelId)}:generateContent";

        var payload = new Dictionary<string, object?>
        {
            ["contents"] = new object[]
            {
                new Dictionary<string, object?>
                {
                    ["role"] = "user",
                    ["parts"] = new object[] { new Dictionary<string, string> { ["text"] = prompt } }
                }
            },
            ["generationConfig"] = new Dictionary<string, object?>
            {
                ["responseModalities"] = new[] { "AUDIO", "TEXT" }
            }
        };

        var json = JsonSerializer.Serialize(payload);
        using var content = new StringContent(json, Encoding.UTF8, "application/json");

        _logger.LogInformation("Calling Gemini Lyria model {Model}.", modelId);
        var response = await _httpClient.PostAsync(url, content, ct);
        var body = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("Gemini error {Status}: {Body}", response.StatusCode, Truncate(body));
            throw new HttpRequestException($"Gemini generateContent {(int)response.StatusCode}: {Truncate(body, 400)}");
        }

        using var doc = JsonDocument.Parse(body);
        var textParts = new List<string>();
        byte[]? audio = null;
        var mime = "application/octet-stream";

        var candidates = doc.RootElement.GetProperty("candidates");
        foreach (var cand in candidates.EnumerateArray())
        {
            if (!cand.TryGetProperty("content", out var contentEl))
                continue;
            if (!contentEl.TryGetProperty("parts", out var parts))
                continue;

            foreach (var part in parts.EnumerateArray())
            {
                if (part.TryGetProperty("text", out var t))
                    textParts.Add(t.GetString() ?? "");

                if (part.TryGetProperty("inlineData", out var inline) || part.TryGetProperty("inline_data", out inline))
                {
                    var m = inline.TryGetProperty("mimeType", out var mt) ? mt.GetString()
                        : inline.TryGetProperty("mime_type", out var mt2) ? mt2.GetString() : null;
                    if (!string.IsNullOrEmpty(m))
                        mime = m!;
                    if (inline.TryGetProperty("data", out var dataEl))
                    {
                        var b64 = dataEl.GetString();
                        if (!string.IsNullOrEmpty(b64))
                            audio = Convert.FromBase64String(b64);
                    }
                }
            }
        }

        if (audio == null || audio.Length == 0)
            throw new InvalidOperationException("No audio inlineData in Gemini response. Check model access (Lyria preview) and response JSON.");

        return (audio, mime, textParts.Count > 0 ? string.Join("\n", textParts) : null);
    }

    private static string Truncate(string s, int max = 200)
        => s.Length <= max ? s : s[..max] + "…";
}
