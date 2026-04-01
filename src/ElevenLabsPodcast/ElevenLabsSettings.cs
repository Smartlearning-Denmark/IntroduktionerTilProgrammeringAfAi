using System.ComponentModel.DataAnnotations;

namespace ElevenLabsPodcast;

public class ElevenLabsSettings
{
    public string ApiKey { get; set; } = string.Empty;

    [Required]
    public string VoiceIdSpeakerA { get; set; } = string.Empty;

    [Required]
    public string VoiceIdSpeakerB { get; set; } = string.Empty;

    public string ModelId { get; set; } = "eleven_multilingual_v2";
}

public class ElevenLabsAppOptions
{
    [Required]
    public string ScriptFilePath { get; set; } = "Prompts/podcast.json";

    [Required]
    public string OutputDirectory { get; set; } = "Output";

    /// <summary>ElevenLabs output_format query value, e.g. mp3_44100_128</summary>
    public string OutputFormat { get; set; } = "mp3_44100_128";

    public string OutputFileNamePrefix { get; set; } = "Podcast";

    /// <summary>Final container: Wav recommended for lossless concat from decoded MP3.</summary>
    public string FinalAudioExtension { get; set; } = ".wav";
}
