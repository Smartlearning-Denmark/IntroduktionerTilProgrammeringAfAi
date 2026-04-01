using System.Text.Json;
using ElevenLabsPodcast;
using ElevenLabsPodcast.Services;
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

builder.Services.AddOptions<ElevenLabsSettings>()
    .Bind(builder.Configuration.GetSection("ElevenLabs"))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddOptions<ElevenLabsAppOptions>()
    .Bind(builder.Configuration.GetSection("ElevenLabsApp"))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddHttpClient<ElevenLabsTtsClient>();

var host = builder.Build();

var logger = host.Services.GetRequiredService<ILoggerFactory>().CreateLogger("ElevenLabsPodcast");
var settings = host.Services.GetRequiredService<IOptions<ElevenLabsSettings>>().Value;
var appOpts = host.Services.GetRequiredService<IOptions<ElevenLabsAppOptions>>().Value;
var tts = host.Services.GetRequiredService<ElevenLabsTtsClient>();

try
{
    logger.LogInformation("Starting ElevenLabs podcast synthesis.");

    if (string.IsNullOrWhiteSpace(settings.ApiKey))
    {
        logger.LogError("ElevenLabs:ApiKey mangler. dotnet user-secrets set \"ElevenLabs:ApiKey\" \"DIN_NØGLE\" --project ElevenLabsPodcast.csproj");
        return 1;
    }

    var baseDir = AppContext.BaseDirectory;
    var scriptPath = Path.GetFullPath(Path.Combine(baseDir, appOpts.ScriptFilePath));
    if (!File.Exists(scriptPath))
    {
        logger.LogError("Manuskriptfil findes ikke: {Path}", scriptPath);
        return 1;
    }

    logger.LogInformation("Læser manuskript: {Path}", scriptPath);
    var json = await File.ReadAllTextAsync(scriptPath);
    var doc = JsonSerializer.Deserialize<PodcastScriptDocument>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
    if (doc?.Segments == null || doc.Segments.Count == 0)
    {
        logger.LogError("Ugyldigt eller tomt manuskript (forventer JSON med segments-array).");
        return 1;
    }

    var outDir = Path.GetFullPath(Path.Combine(baseDir, appOpts.OutputDirectory));
    Directory.CreateDirectory(outDir);
    var tempDir = Path.Combine(outDir, "_segments_" + Guid.NewGuid().ToString("N")[..8]);
    Directory.CreateDirectory(tempDir);

    var segmentPaths = new List<string>();
    var index = 0;
    foreach (var seg in doc.Segments)
    {
        if (string.IsNullOrWhiteSpace(seg.Text))
            continue;

        var voiceId = seg.Speaker.Trim().Equals("B", StringComparison.OrdinalIgnoreCase)
            ? settings.VoiceIdSpeakerB
            : settings.VoiceIdSpeakerA;

        var bytes = await tts.SynthesizeAsync(voiceId, seg.Text.Trim(), CancellationToken.None);
        var segPath = Path.Combine(tempDir, $"seg_{index++:D4}.mp3");
        await File.WriteAllBytesAsync(segPath, bytes);
        segmentPaths.Add(segPath);
    }

    if (segmentPaths.Count == 0)
    {
        logger.LogError("Ingen ikke-tomme segmenter.");
        return 1;
    }

    var stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
    var outWav = Path.Combine(outDir, $"{appOpts.OutputFileNamePrefix}_{stamp}{appOpts.FinalAudioExtension}");
    AudioConcatenator.ConcatenateToWav(segmentPaths, outWav);

    try
    {
        Directory.Delete(tempDir, recursive: true);
    }
    catch (Exception ex)
    {
        logger.LogWarning(ex, "Kunne ikke slette temp-mappe {Dir}", tempDir);
    }

    var meta = new
    {
        generatedAtUtc = DateTime.UtcNow,
        scriptFile = scriptPath,
        segmentCount = segmentPaths.Count,
        outputFile = outWav,
        outputFormat = appOpts.OutputFormat
    };
    await File.WriteAllTextAsync(
        Path.Combine(outDir, $"{appOpts.OutputFileNamePrefix}_{stamp}_metadata.json"),
        JsonSerializer.Serialize(meta, new JsonSerializerOptions { WriteIndented = true }));

    logger.LogInformation("Færdig. Gemt: {Path}", outWav);
    Console.WriteLine($"OK — podcast (WAV) gemt: {outWav}");
    return 0;
}
catch (Exception ex)
{
    logger.LogError(ex, "Fejl.");
    Console.Error.WriteLine($"FEJL: {ex.Message}");
    return 1;
}
