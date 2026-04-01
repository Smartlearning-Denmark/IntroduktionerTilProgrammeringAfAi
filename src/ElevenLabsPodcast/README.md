# ElevenLabsPodcast

To-stemmers podcast: manuskript læses fra **én JSON-fil** ved opstart. Hvert segment syntetiseres med ElevenLabs TTS; segmenter **sammenflettes** til **én WAV-fil** (NAudio).

## Manuskriptformat (`Prompts/podcast.json`)

```json
{
  "segments": [
    { "speaker": "A", "text": "..." },
    { "speaker": "B", "text": "..." }
  ]
}
```

`A` bruger `VoiceIdSpeakerA`, `B` bruger `VoiceIdSpeakerB` (case-insensitive; alt andet end `B` behandles som A).

## Opsætning

1. Sæt `VoiceIdSpeakerA` og `VoiceIdSpeakerB` i `appsettings.json`.
2. API-nøgle:

   ```bash
   dotnet user-secrets set "ElevenLabs:ApiKey" "DIN_NØGLE" --project ElevenLabsPodcast.csproj
   ```

## Kørsel

```bash
dotnet run --project ElevenLabsPodcast.csproj
```

## Output

- `Output/Podcast_yyyyMMdd_HHmmss.wav`
- `Output/Podcast_yyyyMMdd_HHmmss_metadata.json`

## Bemærkninger

- Sammenfletning bruger **MediaFoundationResampler** (Windows) hvis formater afviger.
- `OutputFormat` (fx `mp3_44100_128`) styrer segment-download fra API.
