using NAudio.Wave;

namespace ElevenLabsPodcast.Services;

/// <summary>Decode segment files (MP3 from ElevenLabs) and write one WAV.</summary>
public static class AudioConcatenator
{
    public static void ConcatenateToWav(IReadOnlyList<string> segmentFiles, string outputWavPath)
    {
        if (segmentFiles.Count == 0)
            throw new ArgumentException("No audio segments to concatenate.", nameof(segmentFiles));

        WaveFormat? waveFormat = null;
        WaveFileWriter? writer = null;
        try
        {
            foreach (var path in segmentFiles)
            {
                using var reader = new AudioFileReader(path);
                if (waveFormat == null)
                {
                    waveFormat = reader.WaveFormat;
                    writer = new WaveFileWriter(outputWavPath, waveFormat);
                }

                var wf = waveFormat!;
                var w = writer!;

                IWaveProvider source = reader;
                if (!reader.WaveFormat.Equals(wf))
                    source = new MediaFoundationResampler(reader, wf);

                var buffer = new byte[Math.Max(wf.AverageBytesPerSecond, 4096)];
                int read;
                while ((read = source.Read(buffer, 0, buffer.Length)) > 0)
                    w.Write(buffer, 0, read);
            }
        }
        finally
        {
            writer?.Dispose();
        }
    }
}
