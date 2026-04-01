# Modulintro — programmering med AI og multimedie-API’er

**Kort på engelsk:** This repository is a small **.NET 8** solution with four **standalone console apps**. Each app calls a different external AI or media API (HeyGen video, ElevenLabs speech, Google Gemini / Lyria audio, Gemini image). It is intended as **module introduction material** for learning API integration, prompts as files, and safe handling of secrets — not as a production product.

---

## Hvad er dette?

Samling af **fire uafhængige konsolprogrammer** i C#. De deler ingen fælles bibliotek; hvert projekt har sin egen konfiguration, HTTP-klient, promptfiler og outputmappe. Formålet er at demonstrere, hvordan man bygger små værktøjer oven på kommercielle AI- og medietjenester.

**Forudsætninger**

- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- Aktive konti og API-nøgler hos de tjenester, du vil bruge (HeyGen, ElevenLabs, Google AI — se tabellen nedenfor)
- På Windows anbefales udvikling i Visual Studio eller VS Code; ElevenLabs-podcast-projektet bruger Windows-specifik lydbehandling i nogle tilfælde

## Hurtig start

```bash
git clone https://github.com/Smartlearning-Denmark/IntroduktionerTilProgrammeringAfAi.git
cd Modulintro/src
dotnet build Multimedia.sln
```

Kør ét projekt (eksempel):

```bash
dotnet run --project HeyGenVideo/HeyGenVideo.csproj
```

Sæt miljøvariablen `DOTNET_ENVIRONMENT=Development` (eller kør med Debug i Visual Studio), så **.NET User Secrets** indlæses til API-nøgler. Uden dette vil programmerne typisk mangle nøgler og fejle ved kald til API’erne.

## Projektoversigt

| Projekt | Hvad det gør | API-nøgle (user secret) |
|--------|----------------|-------------------------|
| [HeyGenVideo](src/HeyGenVideo/README.md) | Genererer video via HeyGen | `HeyGen:ApiKey` |
| [ElevenLabsPodcast](src/ElevenLabsPodcast/README.md) | To-stemmets podcast som én lydfil | `ElevenLabs:ApiKey` |
| [GeminiSong](src/GeminiSong/README.md) | Sang/lyd med Lyria (Gemini API) | `Gemini:ApiKey` |
| [NanoBananaComic](src/NanoBananaComic/README.md) | Ét samlet billedoutput (Gemini billedmodel) | `NanoBanana:ApiKey` |

Detaljeret opsætning, promptfiler og outputnavne står i **hvert projekts egen README** under `src/<Projektnavn>/`.

## Konfiguration og sikkerhed

- **API-nøgler** må ikke committes. Brug `dotnet user-secrets` pr. projekt — eksempler findes i de enkelte README-filer.
- Almindelig **appsettings.json** i repo’et indeholder kun ikke-hemmelige indstillinger (modeller, stier, timeouts).
- **Output** skrives typisk til `Output/` under programmets køremappe (fx `bin/Release/net8.0/Output` ved `dotnet run`).

## Struktur i repo’et

```
Modulintro/
├── README.md                 ← denne fil (overblik for nye læsere)
├── .gitignore
└── src/
    ├── README.md             ← teknisk oversigt og konventioner
    ├── Multimedia.sln
    ├── HeyGenVideo/
    ├── ElevenLabsPodcast/
    ├── GeminiSong/
    └── NanoBananaComic/
```

## Kendte begrænsninger

- Ingen fælles GUI, database eller orkestrering mellem projekterne.
- Funktion afhænger af **eksterne tjenesters** priser, kvoter og tilgængelighed.
- Se også projektspecifikke noter i de enkelte README-filer.

## Læs mere

- Fælles konventioner (prompts, filnavne, output): [src/README.md](src/README.md)
