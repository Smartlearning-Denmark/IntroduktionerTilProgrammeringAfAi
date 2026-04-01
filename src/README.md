# Multimedia — .NET solution

> Nyt i repo’et? Start med [README.md i rod](../README.md) for kontekst, forudsætninger og sikkerhed.

Fire **selvstændige** konsolprojekter (ingen delt class library). Hvert projekt har egen konfiguration, HTTP-klient, prompts og output.

## Struktur

| Projekt | Formål |
|---------|--------|
| [HeyGenVideo](HeyGenVideo/README.md) | Video via HeyGen (`/v2/video/generate`) |
| [ElevenLabsPodcast](ElevenLabsPodcast/README.md) | Podcast med to stemmer (TTS + én WAV) |
| [GeminiSong](GeminiSong/README.md) | Sang som lydfil (Lyria / Gemini API) |
| [NanoBananaComic](NanoBananaComic/README.md) | Tegneserie som ét billede (Gemini billedmodel) |

## Byg

```bash
cd src
dotnet build Multimedia.sln
```

## Kør ét projekt

```bash
dotnet run --project HeyGenVideo/HeyGenVideo.csproj
```

Sæt `DOTNET_ENVIRONMENT=Development` (eller kør fra Visual Studio med Debug) så **user secrets** indlæses.

## Konventioner (FK-7 m.m.)

- **Prompts:** UTF-8 tekstfiler under hvert projekts `Prompts/` (kopieres til output ved build).
- **Output:** `Output/` under projektets køremappe (typisk `bin/.../net8.0/Output` ved `dotnet run`). Stier i `appsettings` er relative til **base directory**.
- **Filnavne:** `{Prefix}_yyyyMMdd_HHmmss.{ext}` plus `{Prefix}_yyyyMMdd_HHmmss_metadata.json`.
- **Secrets:** API-nøgler kun via `dotnet user-secrets` eller miljøvariabler — se hvert projekts README.

## Kendte begrænsninger

- Ingen GUI, database eller fælles orkestrering.
- HeyGen/Lyria/billed-API er afhængige af eksterne konti og kvoter.
