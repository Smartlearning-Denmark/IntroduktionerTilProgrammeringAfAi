using System.Text;
using System.Text.Json;
using GeminiSong;
using GeminiSong.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    ContentRootPath = AppContext.BaseDirectory,
    Args = args
});

builder.Configuration
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true, reloadOnChange: true)
    .AddEnvironmentVariables();

if (builder.Environment.IsDevelopment())
    builder.Configuration.AddUserSecrets(typeof(Program).Assembly, optional: true);

builder.Services.AddOptions<GeminiSettings>()
    .Bind(builder.Configuration.GetSection("Gemini"))
    .ValidateOnStart();

builder.Services.AddOptions<GeminiSongAppOptions>()
    .Bind(builder.Configuration.GetSection("GeminiSongApp"))
    .ValidateOnStart();

builder.Services.AddHttpClient<GeminiLyriaClient>();

var host = builder.Build();

var logger = host.Services.GetRequiredService<ILoggerFactory>().CreateLogger("GeminiSong");
var gemini = host.Services.GetRequiredService<IOptions<GeminiSettings>>().Value;
var app = host.Services.GetRequiredService<IOptions<GeminiSongAppOptions>>().Value;
var client = host.Services.GetRequiredService<GeminiLyriaClient>();
client.ConfigureTimeout(TimeSpan.FromSeconds(app.HttpTimeoutSeconds));

try
{
    logger.LogInformation("Starter Gemini Lyria sang-generering.");

    if (string.IsNullOrWhiteSpace(gemini.ApiKey))
    {
        logger.LogError("Gemini:ApiKey mangler. dotnet user-secrets set \"Gemini:ApiKey\" \"DIN_NØGLE\" --project GeminiSong.csproj");
        return 1;
    }

    var baseDir = AppContext.BaseDirectory;
    var stylePath = Path.GetFullPath(Path.Combine(baseDir, app.StylePromptFilePath));
    var lyricsPath = Path.GetFullPath(Path.Combine(baseDir, app.LyricsFilePath));

    if (!File.Exists(stylePath))
    {
        logger.LogError("Mangler style-fil: {Path}", stylePath);
        return 1;
    }

    if (!File.Exists(lyricsPath))
    {
        logger.LogError("Mangler lyrics-fil: {Path}", lyricsPath);
        return 1;
    }

    logger.LogInformation("Læser promptfiler (UTF-8).");
    var style = await File.ReadAllTextAsync(stylePath, Encoding.UTF8);
    var lyrics = await File.ReadAllTextAsync(lyricsPath, Encoding.UTF8);
    var sb = new StringBuilder();
    sb.AppendLine(style.Trim());
    sb.AppendLine();
    sb.AppendLine("Lyrics / sangtekst:");
    sb.AppendLine(lyrics.Trim());

    if (!string.IsNullOrWhiteSpace(app.ExtraPromptFilePath))
    {
        var extraPath = Path.GetFullPath(Path.Combine(baseDir, app.ExtraPromptFilePath));
        if (File.Exists(extraPath))
        {
            var extra = await File.ReadAllTextAsync(extraPath, Encoding.UTF8);
            sb.AppendLine();
            sb.AppendLine(extra.Trim());
        }
    }

    var prompt = sb.ToString();

    using var cts = new CancellationTokenSource();

    async Task<(byte[] Audio, string Mime, string? Text)> TryModel(string model)
    {
        return await client.GenerateMusicAsync(model, prompt, cts.Token);
    }

    byte[] audio;
    string mime;
    string? notes;
    string usedModel;

    try
    {
        (audio, mime, notes) = await TryModel(gemini.ModelPrimary);
        usedModel = gemini.ModelPrimary;
    }
    catch (Exception ex) when (gemini.ModelPrimary != gemini.ModelFallback)
    {
        logger.LogWarning(ex, "Primær model fejlede; prøver fallback {Fallback}.", gemini.ModelFallback);
        (audio, mime, notes) = await TryModel(gemini.ModelFallback);
        usedModel = gemini.ModelFallback;
    }

    var ext = ExtensionForMime(mime);
    var outDir = Path.GetFullPath(Path.Combine(baseDir, app.OutputDirectory));
    Directory.CreateDirectory(outDir);
    var stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
    var audioPath = Path.Combine(outDir, $"{app.OutputFileNamePrefix}_{stamp}{ext}");
    await File.WriteAllBytesAsync(audioPath, audio, cts.Token);

    if (!string.IsNullOrEmpty(notes))
    {
        var notesPath = Path.Combine(outDir, $"{app.OutputFileNamePrefix}_{stamp}_notes.txt");
        await File.WriteAllTextAsync(notesPath, notes, Encoding.UTF8, cts.Token);
    }

    var meta = new
    {
        generatedAtUtc = DateTime.UtcNow,
        model = usedModel,
        mimeType = mime,
        styleFile = stylePath,
        lyricsFile = lyricsPath,
        outputAudio = audioPath,
        description = "Lydfil genereret med Google Gemini API (Lyria). Sprog følger prompt/tekstfiler."
    };
    await File.WriteAllTextAsync(
        Path.Combine(outDir, $"{app.OutputFileNamePrefix}_{stamp}_metadata.json"),
        JsonSerializer.Serialize(meta, new JsonSerializerOptions { WriteIndented = true }),
        cts.Token);

    logger.LogInformation("Færdig. Audio: {Path}", audioPath);
    Console.WriteLine($"OK — sang gemt: {audioPath}");
    return 0;
}
catch (Exception ex)
{
    logger.LogError(ex, "Fejl.");
    Console.Error.WriteLine($"FEJL: {ex.Message}");
    return 1;
}

static string ExtensionForMime(string mime)
{
    if (mime.Contains("mpeg", StringComparison.OrdinalIgnoreCase) || mime.Contains("mp3", StringComparison.OrdinalIgnoreCase))
        return ".mp3";
    if (mime.Contains("wav", StringComparison.OrdinalIgnoreCase))
        return ".wav";
    return ".audio";
}
