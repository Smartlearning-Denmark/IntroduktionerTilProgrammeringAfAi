using System.Text.Json.Serialization;

namespace ElevenLabsPodcast;

public class PodcastScriptDocument
{
    [JsonPropertyName("segments")]
    public List<PodcastSegment> Segments { get; set; } = new();
}

public class PodcastSegment
{
    /// <summary>"A" uses VoiceIdSpeakerA, "B" uses VoiceIdSpeakerB (case-insensitive).</summary>
    [JsonPropertyName("speaker")]
    public string Speaker { get; set; } = "A";

    [JsonPropertyName("text")]
    public string Text { get; set; } = string.Empty;
}
