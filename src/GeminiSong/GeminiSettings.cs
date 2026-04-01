namespace GeminiSong;

public class GeminiSettings
{
    public string ApiKey { get; set; } = string.Empty;

    public string ModelPrimary { get; set; } = "lyria-3-pro-preview";

    public string ModelFallback { get; set; } = "lyria-3-clip-preview";
}

public class GeminiSongAppOptions
{
    public string StylePromptFilePath { get; set; } = "Prompts/style.txt";

    public string LyricsFilePath { get; set; } = "Prompts/lyrics.txt";

    /// <summary>Optional extra instructions merged after style + lyrics.</summary>
    public string? ExtraPromptFilePath { get; set; }

    public string OutputDirectory { get; set; } = "Output";

    public string OutputFileNamePrefix { get; set; } = "GeminiSong";

    public int HttpTimeoutSeconds { get; set; } = 600;
}
