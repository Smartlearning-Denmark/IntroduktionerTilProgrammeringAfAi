namespace NanoBananaComic;

public class NanoBananaSettings
{
    public string ApiKey { get; set; } = string.Empty;

    public string ModelId { get; set; } = "gemini-3.1-flash-image-preview";
}

public class NanoBananaAppOptions
{
    public string PromptFilePath { get; set; } = "Prompts/comic.txt";

    public string OutputDirectory { get; set; } = "Output";

    public string OutputFileNamePrefix { get; set; } = "Comic";

    public int HttpTimeoutSeconds { get; set; } = 300;

    /// <summary>If API returns several images, save this index (0-based).</summary>
    public int PreferredImageIndex { get; set; } = 0;
}
