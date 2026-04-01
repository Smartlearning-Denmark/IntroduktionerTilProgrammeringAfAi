using System.ComponentModel.DataAnnotations;

namespace HeyGenVideo;

public class HeyGenSettings
{
    /// <summary>Set via user secrets (HeyGen:ApiKey), not appsettings.</summary>
    public string ApiKey { get; set; } = string.Empty;

    [Required]
    public string VoiceId { get; set; } = string.Empty;

    /// <summary>Regular video avatar. Mutually exclusive with TalkingPhotoId.</summary>
    public string? AvatarId { get; set; }

    /// <summary>Photo avatar. Mutually exclusive with AvatarId.</summary>
    public string? TalkingPhotoId { get; set; }
}

public class HeyGenAppOptions
{
    [Required]
    public string PromptFilePath { get; set; } = "Prompts/script.txt";

    [Required]
    public string OutputDirectory { get; set; } = "Output";

    /// <summary>Split prompt file into scenes on this marker (e.g. ---). If empty, whole file is one scene.</summary>
    public string SceneSeparator { get; set; } = "---";

    public int VideoWidth { get; set; } = 1280;

    public int VideoHeight { get; set; } = 720;

    public int PollingIntervalSeconds { get; set; } = 5;

    public int MaxWaitMinutes { get; set; } = 30;

    public string OutputFileNamePrefix { get; set; } = "HeyGen";
}
