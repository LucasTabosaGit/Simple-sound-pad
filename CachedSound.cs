using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace SimpleSoundpad;

/// <summary>
/// Carrega um arquivo de áudio inteiro para a memória, já convertido
/// (resample + ajuste de canais) para o formato do mixer. Assim tocar
/// o mesmo som várias vezes não relê o disco nem reconverte.
/// </summary>
public sealed class CachedSound
{
    public float[] AudioData { get; }
    public WaveFormat WaveFormat { get; }
    public string Name { get; }

    public CachedSound(string audioFileName, WaveFormat targetWaveFormat)
    {
        if (!File.Exists(audioFileName))
        {
            throw new FileNotFoundException("Arquivo de áudio não encontrado.", audioFileName);
        }

        Name = Path.GetFileNameWithoutExtension(audioFileName);

        using AudioFileReader audioFileReader = new AudioFileReader(audioFileName);

        ISampleProvider sampleProvider = audioFileReader;

        // Reamostra para a taxa do mixer, se necessário.
        if (sampleProvider.WaveFormat.SampleRate != targetWaveFormat.SampleRate)
        {
            sampleProvider = new WdlResamplingSampleProvider(sampleProvider, targetWaveFormat.SampleRate);
        }

        // Ajusta a quantidade de canais para bater com o mixer.
        sampleProvider = MatchChannels(sampleProvider, targetWaveFormat.Channels);

        WaveFormat = targetWaveFormat;

        List<float> wholeFile = new List<float>((int)(audioFileReader.Length / 4));
        float[] readBuffer = new float[targetWaveFormat.SampleRate * targetWaveFormat.Channels];

        int samplesRead;
        while ((samplesRead = sampleProvider.Read(readBuffer, 0, readBuffer.Length)) > 0)
        {
            wholeFile.AddRange(readBuffer.Take(samplesRead));
        }

        AudioData = wholeFile.ToArray();
    }

    private static ISampleProvider MatchChannels(ISampleProvider provider, int targetChannels)
    {
        int sourceChannels = provider.WaveFormat.Channels;

        if (sourceChannels == targetChannels)
        {
            return provider;
        }

        if (sourceChannels == 1 && targetChannels == 2)
        {
            return new MonoToStereoSampleProvider(provider);
        }

        if (sourceChannels == 2 && targetChannels == 1)
        {
            return new StereoToMonoSampleProvider(provider);
        }

        throw new InvalidOperationException(
            $"Conversão de {sourceChannels} para {targetChannels} canais não é suportada.");
    }
}

/// <summary>
/// Toca um <see cref="CachedSound"/> uma vez. Quando termina, o Read
/// retorna 0 e o MixingSampleProvider remove esta entrada sozinho.
/// </summary>
public sealed class CachedSoundSampleProvider : ISampleProvider
{
    private readonly CachedSound _cachedSound;
    private long _position;

    public CachedSoundSampleProvider(CachedSound cachedSound)
    {
        _cachedSound = cachedSound;
    }

    public WaveFormat WaveFormat => _cachedSound.WaveFormat;

    /// <summary>Nome do som (para a barra de reprodução).</summary>
    public string Name => _cachedSound.Name;

    /// <summary>Pausado: fica no mixer em silêncio, sem avançar a posição.</summary>
    public bool Paused { get; set; }

    private int FramesPerSecond => WaveFormat.SampleRate * WaveFormat.Channels;

    public TimeSpan Duration => TimeSpan.FromSeconds((double)_cachedSound.AudioData.Length / FramesPerSecond);
    public TimeSpan Position => TimeSpan.FromSeconds((double)_position / FramesPerSecond);
    public bool Finished => _position >= _cachedSound.AudioData.Length;

    /// <summary>Pula para uma fração (0..1) do áudio.</summary>
    public void Seek(double fraction)
    {
        long total = _cachedSound.AudioData.Length;
        long pos = (long)(Math.Clamp(fraction, 0, 1) * total);
        pos -= pos % WaveFormat.Channels; // alinha ao quadro (não inverte canais)
        _position = Math.Clamp(pos, 0, total);
    }

    public int Read(float[] buffer, int offset, int count)
    {
        // Pausado: silêncio, mas continua vivo no mixer (não avança).
        if (Paused)
        {
            Array.Clear(buffer, offset, count);
            return count;
        }

        long available = _cachedSound.AudioData.Length - _position;
        int toCopy = (int)Math.Min(available, count);

        if (toCopy <= 0)
        {
            return 0;
        }

        Array.Copy(_cachedSound.AudioData, _position, buffer, offset, toCopy);
        _position += toCopy;
        return toCopy;
    }
}
