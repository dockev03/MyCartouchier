using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace Cartouchier.Services;

/// <summary>
/// Une cartouche en cours de lecture : fichier -> stéréo -> 44,1 kHz -> volume cartouche.
/// Implémente ISampleProvider pour être ajoutée telle quelle au mixeur.
/// <see cref="Read"/> est appelée depuis le thread audio : elle ne lève jamais d'exception.
/// </summary>
internal sealed class CartPlayback : ISampleProvider
{
    private readonly AudioFileReader _reader;
    private readonly ISampleProvider _source;
    private readonly VolumeSampleProvider _volume;
    private long _samplesRead;
    private volatile bool _ended;
    private volatile bool _closed;
    private volatile string? _error;

    public TimeSpan Total { get; }
    public WaveFormat WaveFormat => _volume.WaveFormat;

    /// <summary>Fin de fichier atteinte, erreur de lecture, ou fermeture demandée.</summary>
    public bool Ended => _ended;

    /// <summary>Message d'erreur si la lecture s'est interrompue sur un incident (fichier illisible, clé USB retirée...).</summary>
    public string? Error => _error;

    public TimeSpan Elapsed
    {
        get
        {
            long n = Volatile.Read(ref _samplesRead);
            return TimeSpan.FromSeconds((double)n / (AudioEngine.SampleRate * AudioEngine.Channels));
        }
    }

    private CartPlayback(AudioFileReader reader, ISampleProvider source, VolumeSampleProvider volume)
    {
        _reader = reader;
        _source = source;
        _volume = volume;
        Total = reader.TotalTime;
    }

    /// <summary>Ouvre le fichier et construit la chaîne. Lève une exception si le fichier est illisible.</summary>
    public static CartPlayback Open(string path, int volumePercent)
    {
        var reader = new AudioFileReader(path);
        try
        {
            if (reader.Length <= 0) throw new InvalidDataException("Fichier audio vide.");

            ISampleProvider source = ToStereo(reader);
            if (source.WaveFormat.SampleRate != AudioEngine.SampleRate)
                source = new WdlResamplingSampleProvider(source, AudioEngine.SampleRate);

            var volume = new VolumeSampleProvider(source) { Volume = ToGain(volumePercent) };
            return new CartPlayback(reader, source, volume);
        }
        catch
        {
            reader.Dispose();
            throw;
        }
    }

    public void SetVolume(int percent) => _volume.Volume = ToGain(percent);

    private static float ToGain(int percent) => Math.Clamp(percent, 0, 100) / 100f;

    private static ISampleProvider ToStereo(ISampleProvider input)
    {
        switch (input.WaveFormat.Channels)
        {
            case 1:
                return new MonoToStereoSampleProvider(input);
            case 2:
                return input;
            default:
                // Multicanal (5.1...) : on ne garde que les canaux avant gauche/droite.
                var mux = new MultiplexingSampleProvider(new[] { input }, 2);
                mux.ConnectInputToOutput(0, 0);
                mux.ConnectInputToOutput(1, 1);
                return mux;
        }
    }

    public int Read(Span<float> buffer)
    {
        if (_closed || _ended) return 0;
        try
        {
            // Le mixeur considère qu'une lecture plus courte que demandé = fin de l'entrée :
            // on remplit donc le tampon tant que la source fournit des données.
            int total = 0;
            while (total < buffer.Length)
            {
                int n = _volume.Read(buffer.Slice(total));
                if (n <= 0) break;
                total += n;
            }
            Volatile.Write(ref _samplesRead, Volatile.Read(ref _samplesRead) + total);
            if (total < buffer.Length) _ended = true;
            return total;
        }
        catch (Exception ex)
        {
            // Ne jamais laisser une exception remonter dans le thread audio :
            // seule cette cartouche s'arrête, les autres continuent.
            _error = ex.Message;
            _ended = true;
            Logger.Error("Erreur de lecture pendant la diffusion", ex);
            return 0;
        }
    }

    /// <summary>À appeler APRÈS retrait du mixeur (le retrait attend la fin d'une éventuelle lecture en cours).</summary>
    public void Close()
    {
        _closed = true;
        _ended = true;
        try { _reader.Dispose(); } catch (Exception ex) { Logger.Error("Fermeture du fichier audio", ex); }
    }
}
