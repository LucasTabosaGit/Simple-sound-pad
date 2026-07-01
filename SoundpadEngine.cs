using System.Threading;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace SimpleSoundpad;

/// <summary>
/// Núcleo de áudio: captura o microfone físico, mistura com os efeitos
/// (.mp3) e manda tudo para o dispositivo de saída virtual.
/// </summary>
public sealed class SoundpadEngine : IDisposable
{
    // Anti-corte automático (oculto): tom agudo quase inaudível que segura
    // a transmissão aberta SÓ enquanto um efeito está tocando.
    private const double KeepAliveGain = 0.005;
    private const double KeepAliveHz = 19000;

    private readonly WaveFormat _mixerFormat;
    private readonly MixingSampleProvider _masterMixer;
    private readonly MixingSampleProvider _effectsMixer;
    private readonly VolumeSampleProvider _effectsVolume;
    private readonly VolumeSampleProvider _micVolume;
    private readonly SignalGenerator _keepAlive;

    private readonly WasapiOut _output;
    private readonly WaveInEvent _microphone;
    private readonly BufferedWaveProvider _micBuffer;

    private int _activeEffects;
    private volatile CachedSoundSampleProvider? _current;
    private bool _disposed;

    public WaveFormat MixerFormat => _mixerFormat;

    public float EffectsVolume
    {
        get => _effectsVolume.Volume;
        set => _effectsVolume.Volume = Math.Clamp(value, 0f, 4f);
    }

    public float MicVolume
    {
        get => _micVolume.Volume;
        set => _micVolume.Volume = Math.Clamp(value, 0f, 4f);
    }

    // --- Estado da reprodução atual (para a barra de progresso) ---
    public bool HasCurrent => _current is { Finished: false };
    public bool IsPaused => _current?.Paused ?? false;
    public string? CurrentName => _current?.Name;
    public TimeSpan CurrentPosition => _current?.Position ?? TimeSpan.Zero;
    public TimeSpan CurrentDuration => _current?.Duration ?? TimeSpan.Zero;

    public SoundpadEngine(MMDevice outputDevice, int microphoneDeviceNumber)
    {
        WaveFormat mix = outputDevice.AudioClient.MixFormat;
        int sampleRate = mix.SampleRate;
        int channels = mix.Channels;
        _mixerFormat = WaveFormat.CreateIeeeFloatWaveFormat(sampleRate, channels);

        // Mixer dos efeitos -> volume dos efeitos.
        _effectsMixer = new MixingSampleProvider(_mixerFormat) { ReadFully = true };
        _effectsMixer.MixerInputEnded += OnEffectEnded;
        _effectsVolume = new VolumeSampleProvider(_effectsMixer) { Volume = 1.0f };

        // Microfone físico.
        _microphone = new WaveInEvent
        {
            DeviceNumber = microphoneDeviceNumber,
            WaveFormat = new WaveFormat(44100, 16, 1),
            BufferMilliseconds = 30,
        };

        _micBuffer = new BufferedWaveProvider(_microphone.WaveFormat)
        {
            DiscardOnBufferOverflow = true,
            BufferDuration = TimeSpan.FromMilliseconds(300),
        };

        _microphone.DataAvailable += OnMicData;
        _microphone.RecordingStopped += OnMicStopped;

        ISampleProvider micSample = _micBuffer.ToSampleProvider();
        if (micSample.WaveFormat.SampleRate != sampleRate)
        {
            micSample = new WdlResamplingSampleProvider(micSample, sampleRate);
        }
        micSample = MatchChannels(micSample, channels);
        _micVolume = new VolumeSampleProvider(micSample) { Volume = 1.0f };

        // Tom de fundo anti-corte (começa em silêncio; só liga durante efeitos).
        _keepAlive = new SignalGenerator(sampleRate, channels)
        {
            Type = SignalGeneratorType.Sin,
            Frequency = KeepAliveHz,
            Gain = 0.0,
        };

        // Mixer mestre = microfone + efeitos + tom anti-corte.
        _masterMixer = new MixingSampleProvider(_mixerFormat) { ReadFully = true };
        _masterMixer.AddMixerInput(_micVolume);
        _masterMixer.AddMixerInput(_effectsVolume);
        _masterMixer.AddMixerInput(_keepAlive);

        _output = new WasapiOut(outputDevice, AudioClientShareMode.Shared, useEventSync: true, latency: 80);
        _output.Init(_masterMixer);
    }

    public void Start()
    {
        _output.Play();
        _microphone.StartRecording();
    }

    /// <summary>Toca um som já em cache (dispara junto com o que estiver tocando).</summary>
    public void Play(CachedSound sound)
    {
        var provider = new CachedSoundSampleProvider(sound);
        _effectsMixer.AddMixerInput(provider);
        _current = provider;
        Interlocked.Increment(ref _activeEffects);
        UpdateKeepAlive();
    }

    /// <summary>Corta todos os efeitos (não afeta o microfone).</summary>
    public void StopAllEffects()
    {
        _effectsMixer.RemoveAllMixerInputs();
        _current = null;
        Interlocked.Exchange(ref _activeEffects, 0);
        UpdateKeepAlive();
    }

    /// <summary>Para apenas o som atual.</summary>
    public void StopCurrent()
    {
        var c = _current;
        if (c is null) return;
        _effectsMixer.RemoveMixerInput(c);
        _current = null;
        if (Interlocked.Decrement(ref _activeEffects) < 0) Interlocked.Exchange(ref _activeEffects, 0);
        UpdateKeepAlive();
    }

    /// <summary>Pausa/continua o som atual.</summary>
    public void TogglePause()
    {
        var c = _current;
        if (c is not null) c.Paused = !c.Paused;
    }

    /// <summary>Pula o som atual para uma fração (0..1).</summary>
    public void SeekCurrent(double fraction) => _current?.Seek(fraction);

    private void OnEffectEnded(object? sender, SampleProviderEventArgs e)
    {
        if (ReferenceEquals(e.SampleProvider, _current)) _current = null;
        if (Interlocked.Decrement(ref _activeEffects) < 0) Interlocked.Exchange(ref _activeEffects, 0);
        UpdateKeepAlive();
    }

    /// <summary>Liga o tom anti-corte só quando há efeito tocando.</summary>
    private void UpdateKeepAlive()
    {
        _keepAlive.Gain = _activeEffects > 0 ? KeepAliveGain : 0.0;
    }

    private void OnMicData(object? sender, WaveInEventArgs e)
    {
        _micBuffer.AddSamples(e.Buffer, 0, e.BytesRecorded);
    }

    private void OnMicStopped(object? sender, StoppedEventArgs e)
    {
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
            $"A saída usa {targetChannels} canais; conversão a partir de " +
            $"{sourceChannels} não é suportada. Use uma saída estéreo (2 canais).");
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        try { _microphone.StopRecording(); } catch { }
        _microphone.DataAvailable -= OnMicData;
        _microphone.RecordingStopped -= OnMicStopped;
        _microphone.Dispose();

        try { _output.Stop(); } catch { }
        _output.Dispose();
    }
}
