# GeminiSong

Genererer **én lydfil** med **Lyria** via **Gemini API** (`generateContent` med `responseModalities`: AUDIO + TEXT).

## Modeller

- Primær: `lyria-3-pro-preview` (konfigurerbar)
- Fallback: `lyria-3-clip-preview` hvis primær fejler (fx adgang)

## Inputfiler (UTF-8)

- `Prompts/style.txt` — stil og instruktioner
- `Prompts/lyrics.txt` — sangtekst / tema
- Valgfrit: `GeminiSongApp:ExtraPromptFilePath` til ekstra instruktioner

**Sprog** i filerne styrer typisk output-sprog.

## Opsætning

```bash
dotnet user-secrets set "Gemini:ApiKey" "DIN_NØGLE" --project GeminiSong.csproj
```

Kræver API-adgang til Lyria (Google AI / betalt preview — se Google-dokumentation).

## Kørsel

```bash
dotnet run --project GeminiSong.csproj
```

## Output

- `Output/GeminiSong_yyyyMMdd_HHmmss.mp3` (eller `.wav` afhængigt af svar)
- `Output/GeminiSong_yyyyMMdd_HHmmss_notes.txt` — evt. tekstdele fra modellen
- `Output/GeminiSong_yyyyMMdd_HHmmss_metadata.json`

## Teknisk

REST: `POST https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent` med header `x-goog-api-key`.
