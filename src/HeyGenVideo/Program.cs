using System.Text;
using System.Text.Json;
using HeyGenVideo;
using HeyGenVideo.Services;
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

// Console apps default to Production; load user secrets whenever present so HeyGen:ApiKey works with plain `dotnet run`.
builder.Configuration.AddUserSecrets(typeof(Program).Assembly, optional: true);

builder.Services.AddOptions<HeyGenSettings>()
    .Bind(builder.Configuration.GetSection("HeyGen"))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddOptions<HeyGenAppOptions>()
    .Bind(builder.Configuration.GetSection("HeyGenApp"))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddHttpClient<HeyGenVideoService>();

var host = builder.Build();

var logger = host.Services.GetRequiredService<ILoggerFactory>().CreateLogger("HeyGenVideo");
var appOpts = host.Services.GetRequiredService<IOptions<HeyGenAppOptions>>().Value;
var heyGenSettings = host.Services.GetRequiredService<IOptions<HeyGenSettings>>().Value;
var service = host.Services.GetRequiredService<HeyGenVideoService>();

try
{
    logger.LogInformation("Starting HeyGen video generation.");

    if (string.IsNullOrWhiteSpace(heyGenSettings.ApiKey))
    {
        logger.LogError("HeyGen:ApiKey is missing. Set user secret: dotnet user-secrets set \"HeyGen:ApiKey\" \"YOUR_KEY\" --project path/to/HeyGenVideo.csproj");
        return 1;
    }

    var baseDir = AppContext.BaseDirectory;
    var promptPath = Path.GetFullPath(Path.Combine(baseDir, appOpts.PromptFilePath));
    if (!File.Exists(promptPath))
    {
        logger.LogError("Prompt file not found: {Path}", promptPath);
        return 1;
    }

    logger.LogInformation("Reading prompt file: {Path}", promptPath);
    var rawText = await File.ReadAllTextAsync(promptPath, Encoding.UTF8);
    var scenes = ParseScenes(rawText, appOpts.SceneSeparator);
    if (scenes.Count == 0)
    {
        logger.LogError("No scene text after parsing prompt file.");
        return 1;
    }

    var dimension = new VideoDimension { Width = appOpts.VideoWidth, Height = appOpts.VideoHeight };
    using var cts = new CancellationTokenSource();
    var videoId = await service.CreateVideoAsync(scenes, dimension, cts.Token);
    logger.LogInformation("Video job created. VideoId={VideoId}", videoId);

    var deadline = DateTime.UtcNow.AddMinutes(appOpts.MaxWaitMinutes);
    VideoStatusData? last = null;
    while (DateTime.UtcNow < deadline)
    {
        await Task.Delay(TimeSpan.FromSeconds(appOpts.PollingIntervalSeconds), cts.Token);
        last = await service.GetVideoStatusAsync(videoId, cts.Token);
        logger.LogInformation("Status: {Status}", last.Status);

        if (string.Equals(last.Status, "completed", StringComparison.OrdinalIgnoreCase))
            break;
        if (string.Equals(last.Status, "failed", StringComparison.OrdinalIgnoreCase))
        {
            logger.LogError("HeyGen reported failed. Error: {Error}", last.Error?.ToString());
            return 1;
        }
    }

    if (last == null || !string.Equals(last.Status, "completed", StringComparison.OrdinalIgnoreCase))
    {
        logger.LogError("Timed out waiting for video after {Minutes} minutes.", appOpts.MaxWaitMinutes);
        return 1;
    }

    if (string.IsNullOrEmpty(last.VideoUrl))
    {
        logger.LogError("Completed but no video_url in response.");
        return 1;
    }

    var outDir = Path.GetFullPath(Path.Combine(baseDir, appOpts.OutputDirectory));
    Directory.CreateDirectory(outDir);
    var stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
    var fileName = $"{appOpts.OutputFileNamePrefix}_{stamp}.mp4";
    var outPath = Path.Combine(outDir, fileName);

    await service.DownloadVideoAsync(last.VideoUrl, outPath, cts.Token);

    var meta = new
    {
        generatedAtUtc = DateTime.UtcNow,
        inputFile = promptPath,
        videoId,
        outputFile = outPath,
        status = last.Status
    };
    await File.WriteAllTextAsync(
        Path.Combine(outDir, $"{appOpts.OutputFileNamePrefix}_{stamp}_metadata.json"),
        JsonSerializer.Serialize(meta, new JsonSerializerOptions { WriteIndented = true }),
        cts.Token);

    logger.LogInformation("Success. Saved: {Path}", outPath);
    Console.WriteLine($"OK — video saved to: {outPath}");
    return 0;
}
catch (Exception ex)
{
    logger.LogError(ex, "Unhandled error.");
    Console.Error.WriteLine($"FEJL: {ex.Message}");
    return 1;
}

static List<VideoScene> ParseScenes(string raw, string separator)
{
    var parts = string.IsNullOrEmpty(separator.Trim())
        ? new[] { raw }
        : raw.Split(separator, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

    return parts
        .Select(t => t.Trim())
        .Where(t => t.Length > 0)
        .Select(t => new VideoScene { Text = t, Duration = 0 })
        .ToList();
}
