using System.Text;
using System.Text.Json;
using NanoBananaComic;
using NanoBananaComic.Services;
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

builder.Services.AddOptions<NanoBananaSettings>()
    .Bind(builder.Configuration.GetSection("NanoBanana"))
    .ValidateOnStart();

builder.Services.AddOptions<NanoBananaAppOptions>()
    .Bind(builder.Configuration.GetSection("NanoBananaApp"))
    .ValidateOnStart();

builder.Services.AddHttpClient<GeminiImageClient>();

var host = builder.Build();

var logger = host.Services.GetRequiredService<ILoggerFactory>().CreateLogger("NanoBananaComic");
var settings = host.Services.GetRequiredService<IOptions<NanoBananaSettings>>().Value;
var app = host.Services.GetRequiredService<IOptions<NanoBananaAppOptions>>().Value;
var client = host.Services.GetRequiredService<GeminiImageClient>();
client.ConfigureTimeout(TimeSpan.FromSeconds(app.HttpTimeoutSeconds));

try
{
    logger.LogInformation("Starter Nano Banana (Gemini) tegneserie-billede.");

    if (string.IsNullOrWhiteSpace(settings.ApiKey))
    {
        logger.LogError("NanoBanana:ApiKey mangler. dotnet user-secrets set \"NanoBanana:ApiKey\" \"DIN_NØGLE\" --project NanoBananaComic.csproj");
        return 1;
    }

    var baseDir = AppContext.BaseDirectory;
    var promptPath = Path.GetFullPath(Path.Combine(baseDir, app.PromptFilePath));
    if (!File.Exists(promptPath))
    {
        logger.LogError("Promptfil findes ikke: {Path}", promptPath);
        return 1;
    }

    logger.LogInformation("Læser prompt: {Path}", promptPath);
    var prompt = await File.ReadAllTextAsync(promptPath, Encoding.UTF8);
    if (string.IsNullOrWhiteSpace(prompt))
    {
        logger.LogError("Tom promptfil.");
        return 1;
    }

    using var cts = new CancellationTokenSource();
    var images = await client.GenerateImagesAsync(prompt.Trim(), cts.Token);

    var idx = Math.Clamp(app.PreferredImageIndex, 0, images.Count - 1);
    var (bytes, mime) = images[idx];

    var ext = mime.Contains("jpeg", StringComparison.OrdinalIgnoreCase) || mime.Contains("jpg", StringComparison.OrdinalIgnoreCase)
        ? ".jpg"
        : ".png";

    var outDir = Path.GetFullPath(Path.Combine(baseDir, app.OutputDirectory));
    Directory.CreateDirectory(outDir);
    var stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
    var outPath = Path.Combine(outDir, $"{app.OutputFileNamePrefix}_{stamp}{ext}");
    await File.WriteAllBytesAsync(outPath, bytes, cts.Token);

    var meta = new
    {
        generatedAtUtc = DateTime.UtcNow,
        model = settings.ModelId,
        promptFile = promptPath,
        imageCountReturned = images.Count,
        imageIndexSaved = idx,
        mimeType = mime,
        outputFile = outPath,
        note = "Ét generateContent-kald. SynthID/vandmærke kan være til stede (forventet fra Google)."
    };
    await File.WriteAllTextAsync(
        Path.Combine(outDir, $"{app.OutputFileNamePrefix}_{stamp}_metadata.json"),
        JsonSerializer.Serialize(meta, new JsonSerializerOptions { WriteIndented = true }),
        cts.Token);

    logger.LogInformation("Færdig. Billede: {Path}", outPath);
    Console.WriteLine($"OK — billede gemt: {outPath}");
    return 0;
}
catch (Exception ex)
{
    logger.LogError(ex, "Fejl.");
    Console.Error.WriteLine($"FEJL: {ex.Message}");
    return 1;
}
