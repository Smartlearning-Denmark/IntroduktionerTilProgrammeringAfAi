# HeyGenVideo

Konsolapp der genererer video via HeyGen API (`POST /v2/video/generate`, status `GET /v1/video_status.get`), samme mønster som CourseBuilder `HeygenService`.

## Opsætning

1. Sæt `VoiceId` og enten `AvatarId` eller `TalkingPhotoId` i `appsettings.json`.
2. API-nøgle (hemmelig):

   ```bash
   dotnet user-secrets set "HeyGen:ApiKey" "DIN_NØGLE" --project HeyGenVideo.csproj
   ```

3. Rediger `Prompts/script.txt` (UTF-8). Flere scener: adskil med en linje der kun er `---` (konfigurerbart via `HeyGenApp:SceneSeparator`).

## Kørsel

```bash
dotnet run --project HeyGenVideo.csproj
```

Sæt `DOTNET_ENVIRONMENT=Development` for user secrets og evt. `appsettings.Development.json`.

## Output

- Video: `Output/HeyGen_yyyyMMdd_HHmmss.mp4`
- Metadata: `Output/HeyGen_yyyyMMdd_HHmmss_metadata.json`

## Kendte begrænsninger

- HeyGen-job kan tage lang tid; justér `MaxWaitMinutes` og `PollingIntervalSeconds`.
- Download-URLs kan udløbe; app henter straks efter `completed`.
