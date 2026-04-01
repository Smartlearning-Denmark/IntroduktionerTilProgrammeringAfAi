using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace HeyGenVideo.Services;

public class HeyGenVideoService
{
    private readonly HttpClient _httpClient;
    private readonly HeyGenSettings _settings;
    private readonly ILogger<HeyGenVideoService> _logger;

    public HeyGenVideoService(HttpClient httpClient, IOptions<HeyGenSettings> settings, ILogger<HeyGenVideoService> logger)
    {
        _httpClient = httpClient;
        _settings = settings.Value;
        _logger = logger;
        _httpClient.BaseAddress = new Uri("https://api.heygen.com");
        _httpClient.DefaultRequestHeaders.Remove("X-Api-Key");
        _httpClient.DefaultRequestHeaders.TryAddWithoutValidation("X-Api-Key", _settings.ApiKey);
    }

    public async Task<string> CreateVideoAsync(IReadOnlyList<VideoScene> scenes, VideoDimension dimension, CancellationToken ct)
    {
        if (scenes.Count == 0)
            throw new ArgumentException("At least one scene is required.", nameof(scenes));

        var useAvatarId = _settings.AvatarId;
        var useTalkingPhotoId = _settings.TalkingPhotoId;
        var hasAvatarId = !string.IsNullOrWhiteSpace(useAvatarId);
        var hasTalkingPhotoId = !string.IsNullOrWhiteSpace(useTalkingPhotoId);

        if (hasAvatarId && hasTalkingPhotoId)
            throw new InvalidOperationException("Specify only one of AvatarId or TalkingPhotoId in configuration.");
        if (!hasAvatarId && !hasTalkingPhotoId)
            throw new InvalidOperationException("Configure either AvatarId or TalkingPhotoId.");

        var videoInputs = scenes.Select(scene => new VideoInput
        {
            Character = hasTalkingPhotoId
                ? new Character { Type = "talking_photo", TalkingPhotoId = useTalkingPhotoId }
                : new Character { Type = "avatar", AvatarId = useAvatarId, AvatarStyle = "normal" },
            Voice = new Voice
            {
                Type = "text",
                InputText = scene.Text,
                VoiceId = _settings.VoiceId
            },
            Background = new Background { Type = "color", Value = "#FFFFFF" }
        }).ToList();

        var request = new HeygenVideoRequest { VideoInputs = videoInputs, Dimension = dimension };
        var json = JsonSerializer.Serialize(request);
        using var content = new StringContent(json, Encoding.UTF8, "application/json");

        _logger.LogInformation("Calling HeyGen POST /v2/video/generate.");
        var response = await _httpClient.PostAsync("/v2/video/generate", content, ct);
        var body = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("HeyGen generate failed: {Status} {Body}", response.StatusCode, TruncateForLog(body));
            throw new HttpRequestException($"HeyGen API error {(int)response.StatusCode}: {TruncateForLog(body, 500)}");
        }

        var videoResponse = JsonSerializer.Deserialize<HeygenVideoResponse>(body);
        if (string.IsNullOrEmpty(videoResponse?.Data?.VideoId))
            throw new InvalidOperationException("HeyGen response missing video_id.");

        return videoResponse.Data.VideoId;
    }

    public async Task<VideoStatusData> GetVideoStatusAsync(string videoId, CancellationToken ct)
    {
        var response = await _httpClient.GetAsync($"/v1/video_status.get?video_id={Uri.EscapeDataString(videoId)}", ct);
        var body = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("HeyGen status failed: {Status}", response.StatusCode);
            throw new HttpRequestException($"Status check failed {(int)response.StatusCode}");
        }

        var statusResponse = JsonSerializer.Deserialize<VideoStatusResponse>(body);
        if (statusResponse?.Data == null)
            throw new InvalidOperationException("Invalid HeyGen status response.");

        return statusResponse.Data;
    }

    public async Task DownloadVideoAsync(string videoUrl, string destinationPath, CancellationToken ct)
    {
        _logger.LogInformation("Downloading video to {Path}.", destinationPath);
        using var downloadClient = new HttpClient();
        using var resp = await downloadClient.GetAsync(videoUrl, HttpCompletionOption.ResponseHeadersRead, ct);
        resp.EnsureSuccessStatusCode();
        await using var fs = File.Create(destinationPath);
        await resp.Content.CopyToAsync(fs, ct);
    }

    private static string TruncateForLog(string s, int max = 200)
    {
        if (string.IsNullOrEmpty(s)) return "";
        return s.Length <= max ? s : s[..max] + "…";
    }
}
