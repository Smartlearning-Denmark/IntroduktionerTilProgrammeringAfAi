using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace NanoBananaComic.Services;

public class GeminiImageClient
{
    private readonly HttpClient _httpClient;
    private readonly NanoBananaSettings _settings;
    private readonly ILogger<GeminiImageClient> _logger;

    public GeminiImageClient(HttpClient httpClient, IOptions<NanoBananaSettings> settings, ILogger<GeminiImageClient> logger)
    {
        _httpClient = httpClient;
        _settings = settings.Value;
        _logger = logger;
        _httpClient.DefaultRequestHeaders.TryAddWithoutValidation("x-goog-api-key", _settings.ApiKey);
    }

    public void ConfigureTimeout(TimeSpan t) => _httpClient.Timeout = t;

    /// <summary>Extract one or more images from generateContent response.</summary>
    public async Task<IReadOnlyList<(byte[] Bytes, string Mime)>> GenerateImagesAsync(string prompt, CancellationToken ct)
    {
        var model = _settings.ModelId;
        var url = $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(model)}:generateContent";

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
                ["responseModalities"] = new[] { "TEXT", "IMAGE" }
            }
        };

        var json = JsonSerializer.Serialize(payload);
        using var content = new StringContent(json, Encoding.UTF8, "application/json");

        _logger.LogInformation("Calling Gemini image model {Model}.", model);
        var response = await _httpClient.PostAsync(url, content, ct);
        var body = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("Gemini image error {Status}: {Body}", response.StatusCode, Truncate(body));
            throw new HttpRequestException($"Gemini image {(int)response.StatusCode}: {Truncate(body, 400)}");
        }

        var images = new List<(byte[], string)>();
        using var doc = JsonDocument.Parse(body);

        if (!doc.RootElement.TryGetProperty("candidates", out var candidates))
            throw new InvalidOperationException("Response missing candidates.");

        foreach (var cand in candidates.EnumerateArray())
        {
            if (!cand.TryGetProperty("content", out var contentEl))
                continue;
            if (!contentEl.TryGetProperty("parts", out var parts))
                continue;

            foreach (var part in parts.EnumerateArray())
            {
                if (!part.TryGetProperty("inlineData", out var inline) && !part.TryGetProperty("inline_data", out inline))
                    continue;

                var mime = "image/png";
                if (inline.TryGetProperty("mimeType", out var mt))
                    mime = mt.GetString() ?? mime;
                else if (inline.TryGetProperty("mime_type", out var mt2))
                    mime = mt2.GetString() ?? mime;

                if (!inline.TryGetProperty("data", out var dataEl))
                    continue;
                var b64 = dataEl.GetString();
                if (string.IsNullOrEmpty(b64))
                    continue;
                images.Add((Convert.FromBase64String(b64), mime));
            }
        }

        if (images.Count == 0)
            throw new InvalidOperationException("No image inlineData in response. Try adjusting prompt or model.");

        return images;
    }

    private static string Truncate(string s, int max = 200)
        => s.Length <= max ? s : s[..max] + "…";
}
