using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ElevenLabsPodcast.Services;

public class ElevenLabsTtsClient
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    private readonly HttpClient _httpClient;
    private readonly ElevenLabsSettings _settings;
    private readonly ElevenLabsAppOptions _app;
    private readonly ILogger<ElevenLabsTtsClient> _logger;

    public ElevenLabsTtsClient(
        HttpClient httpClient,
        IOptions<ElevenLabsSettings> settings,
        IOptions<ElevenLabsAppOptions> app,
        ILogger<ElevenLabsTtsClient> logger)
    {
        _httpClient = httpClient;
        _settings = settings.Value;
        _app = app.Value;
        _logger = logger;
        _httpClient.BaseAddress = new Uri("https://api.elevenlabs.io");
        _httpClient.DefaultRequestHeaders.Remove("xi-api-key");
        _httpClient.DefaultRequestHeaders.TryAddWithoutValidation("xi-api-key", _settings.ApiKey);
    }

    public async Task<byte[]> SynthesizeAsync(string voiceId, string text, CancellationToken ct)
    {
        var url = $"/v1/text-to-speech/{Uri.EscapeDataString(voiceId)}?output_format={Uri.EscapeDataString(_app.OutputFormat)}";
        var body = JsonSerializer.Serialize(new { text, model_id = _settings.ModelId }, JsonOpts);
        using var content = new StringContent(body, Encoding.UTF8, "application/json");

        _logger.LogInformation("ElevenLabs TTS request for voice {VoiceId} ({Chars} chars).", voiceId, text.Length);
        var response = await _httpClient.PostAsync(url, content, ct);
        if (!response.IsSuccessStatusCode)
        {
            var err = await response.Content.ReadAsStringAsync(ct);
            _logger.LogError("TTS failed {Status}: {Body}", response.StatusCode, err.Length > 300 ? err[..300] : err);
            throw new HttpRequestException($"ElevenLabs TTS {(int)response.StatusCode}");
        }

        return await response.Content.ReadAsByteArrayAsync(ct);
    }
}
