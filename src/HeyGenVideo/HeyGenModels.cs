using System.Text.Json.Serialization;

namespace HeyGenVideo;

public class VideoScene
{
    [JsonPropertyName("text")]
    public string Text { get; set; } = string.Empty;

    [JsonPropertyName("duration")]
    public int Duration { get; set; }
}

public class HeygenVideoRequest
{
    [JsonPropertyName("video_inputs")]
    public List<VideoInput> VideoInputs { get; set; } = new();

    [JsonPropertyName("dimension")]
    public VideoDimension? Dimension { get; set; }
}

public class VideoInput
{
    [JsonPropertyName("character")]
    public Character Character { get; set; } = new();

    [JsonPropertyName("voice")]
    public Voice Voice { get; set; } = new();

    [JsonPropertyName("background")]
    public Background? Background { get; set; }
}

public class Character
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "avatar";

    [JsonPropertyName("avatar_id")]
    public string? AvatarId { get; set; }

    [JsonPropertyName("talking_photo_id")]
    public string? TalkingPhotoId { get; set; }

    [JsonPropertyName("avatar_style")]
    public string? AvatarStyle { get; set; }
}

public class Voice
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "text";

    [JsonPropertyName("input_text")]
    public string InputText { get; set; } = string.Empty;

    [JsonPropertyName("voice_id")]
    public string VoiceId { get; set; } = string.Empty;
}

public class Background
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "color";

    [JsonPropertyName("value")]
    public string Value { get; set; } = "#FFFFFF";
}

public class VideoDimension
{
    [JsonPropertyName("width")]
    public int Width { get; set; }

    [JsonPropertyName("height")]
    public int Height { get; set; }
}

public class HeygenVideoResponse
{
    [JsonPropertyName("code")]
    public int Code { get; set; }

    [JsonPropertyName("data")]
    public VideoData? Data { get; set; }

    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;
}

public class VideoData
{
    [JsonPropertyName("video_id")]
    public string VideoId { get; set; } = string.Empty;
}

public class VideoStatusResponse
{
    [JsonPropertyName("code")]
    public int Code { get; set; }

    [JsonPropertyName("data")]
    public VideoStatusData? Data { get; set; }

    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;
}

public class VideoStatusData
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;

    [JsonPropertyName("video_url")]
    public string? VideoUrl { get; set; }

    [JsonPropertyName("thumbnail_url")]
    public string? ThumbnailUrl { get; set; }

    [JsonPropertyName("duration")]
    public double? Duration { get; set; }

    [JsonPropertyName("error")]
    public object? Error { get; set; }
}
