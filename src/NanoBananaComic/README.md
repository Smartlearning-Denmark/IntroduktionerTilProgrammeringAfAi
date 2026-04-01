# NanoBananaComic

Ét **generateContent**-kald til **Gemini API** med model **`gemini-3.1-flash-image-preview`** (Nano Banana 2). Prompt læses fra tekstfil; ét samlet billedoutput (PNG/JPEG).

## Opsætning

```bash
dotnet user-secrets set "NanoBanana:ApiKey" "DIN_NØGLE" --project NanoBananaComic.csproj
```

Model kan ændres i `appsettings.json` under `NanoBanana:ModelId`.

## Prompt

Rediger `Prompts/comic.txt` (UTF-8). Beskriv hele tegneserien i **ét** billede (fx flere paneler i samme komposition).

## Kørsel

```bash
dotnet run --project NanoBananaComic.csproj
```

## Output

- `Output/Comic_yyyyMMdd_HHmmss.png` (eller `.jpg`)
- `Output/Comic_yyyyMMdd_HHmmss_metadata.json`

Hvis API returnerer flere billeder, vælges index `NanoBananaApp:PreferredImageIndex` (standard 0).

## Bemærkning

Google kan tilføje **SynthID** / vandmærke — det er forventet og acceptabelt ifølge projektafklaring.
