using Cartouchier.Models;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

// WasapiOut est imposé par le cahier des charges ; NAudio 3 le marque obsolète au profit de
// WasapiPlayer mais il reste pleinement fonctionnel.
#pragma warning disable CS0618

namespace Cartouchier.Services;

public sealed record AudioDevice(string Id, string Name);

public readonly record struct CartProgress(TimeSpan Elapsed, TimeSpan Total)
{
    public TimeSpan Remaining => Total > Elapsed ? Total - Elapsed : TimeSpan.Zero;
    public double Fraction => Total.TotalSeconds <= 0 ? 0 : Math.Clamp(Elapsed / Total, 0, 1);
}

/// <param name="Ok">Une sortie est ouverte et fonctionne.</param>
/// <param name="DeviceId">ID du périphérique réellement utilisé, null = sortie par défaut de Windows.</param>
/// <param name="FellBackToDefault">Le périphérique demandé était absent/refusé : retour sur la sortie par défaut.</param>
/// <param name="Error">Raison de l'échec si !Ok.</param>
public sealed record OpenOutputResult(bool Ok, string? DeviceId, bool FellBackToDefault, string? Error);

/// <summary>
/// Une sortie WASAPI partagée, alimentée par un mixeur (44,1 kHz, stéréo, float).
/// Toutes les méthodes publiques sont à appeler depuis le thread UI ; seul le thread audio de
/// NAudio lit le mixeur. L'état est consulté par le timer de l'UI via <see cref="Poll"/>.
/// </summary>
public sealed class AudioEngine : IDisposable
{
    public const int SampleRate = 44100;
    public const int Channels = 2;
    private const int LatencyMs = 100;

    public static readonly string[] SupportedExtensions = { ".mp3", ".wav", ".flac", ".m4a", ".aac", ".aif", ".aiff" };

    private readonly MixingSampleProvider _mixer;
    private readonly VolumeSampleProvider _master;
    private readonly Dictionary<Cart, CartPlayback> _playing = new();

    private WasapiOut? _out;
    private MMDevice? _device;
    private string? _deviceId;
    private string? _lostMessage; // posé par le thread audio, consommé par Poll()
    private bool _disposed;

    /// <summary>La sortie audio a disparu (carte USB débranchée...). Levé depuis Poll(), donc sur le thread UI.</summary>
    public event Action<string>? OutputLost;

    /// <summary>Une cartouche s'est arrêtée sur une erreur de lecture. Levé depuis Poll().</summary>
    public event Action<Cart, string>? PlaybackFailed;

    public AudioEngine()
    {
        _mixer = new MixingSampleProvider(WaveFormat.CreateIeeeFloatWaveFormat(SampleRate, Channels)) { ReadFully = true };
        _master = new VolumeSampleProvider(_mixer) { Volume = 1f };
    }

    public bool OutputAvailable => _out is not null;

    /// <summary>ID du périphérique utilisé ; null = sortie par défaut (ou aucune sortie).</summary>
    public string? CurrentDeviceId => _deviceId;

    public int PlayingCount => _playing.Count;

    /// <summary>Volume général 0-100, appliqué en sortie du mixeur.</summary>
    public int MasterVolume
    {
        get => (int)Math.Round(_master.Volume * 100);
        set => _master.Volume = Math.Clamp(value, 0, 100) / 100f;
    }

    // ---------- Sortie audio ----------

    public IReadOnlyList<AudioDevice> GetDevices()
    {
        var list = new List<AudioDevice>();
        try
        {
            using var enumerator = new MMDeviceEnumerator();
            foreach (var d in enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active))
            {
                try { list.Add(new AudioDevice(d.ID, d.FriendlyName)); }
                catch (Exception ex) { Logger.Error("Périphérique audio illisible", ex); }
                finally { d.Dispose(); }
            }
        }
        catch (Exception ex)
        {
            Logger.Error("Impossible de lister les périphériques audio", ex);
        }
        return list;
    }

    /// <summary>
    /// (Ré)ouvre la sortie. Arrête toutes les cartouches. Essaie le périphérique demandé,
    /// puis la sortie par défaut de Windows. Ne lève jamais d'exception.
    /// </summary>
    public OpenOutputResult OpenOutput(string? preferredDeviceId, bool allowDefaultFallback = true)
    {
        StopAll();
        CloseOutput();

        bool wantedSpecific = !string.IsNullOrEmpty(preferredDeviceId);
        if (wantedSpecific)
        {
            if (TryOpen(preferredDeviceId, out _))
                return new OpenOutputResult(true, preferredDeviceId, false, null);
            if (!allowDefaultFallback)
                return new OpenOutputResult(false, null, false, "Périphérique audio indisponible.");
            Logger.Info("Périphérique audio demandé indisponible, retour sur la sortie par défaut");
        }
        else if (!allowDefaultFallback)
        {
            return new OpenOutputResult(false, null, false, "Aucune sortie configurée.");
        }

        if (TryOpen(null, out var error))
            return new OpenOutputResult(true, null, wantedSpecific, null);

        return new OpenOutputResult(false, null, false, error);
    }

    private bool TryOpen(string? deviceId, out string? error)
    {
        MMDevice? device = null;
        WasapiOut? output = null;
        try
        {
            if (deviceId is not null)
            {
                using var enumerator = new MMDeviceEnumerator();
                device = enumerator.GetDevice(deviceId);
                if (device.State != DeviceState.Active)
                    throw new InvalidOperationException("Le périphérique audio n'est pas actif.");
            }

            output = device is null
                ? new WasapiOut(AudioClientShareMode.Shared, true, LatencyMs)
                : new WasapiOut(device, AudioClientShareMode.Shared, true, LatencyMs);
            output.PlaybackStopped += OnPlaybackStopped;
            output.Init(new SampleToWaveProvider(_master));
            output.Play();

            _out = output;
            _device = device;
            _deviceId = deviceId;
            Interlocked.Exchange(ref _lostMessage, null);
            error = null;
            return true;
        }
        catch (Exception ex)
        {
            Logger.Error("Ouverture de la sortie audio impossible", ex);
            try { output?.Dispose(); } catch { /* déjà en échec */ }
            try { device?.Dispose(); } catch { /* idem */ }
            error = ex.Message;
            return false;
        }
    }

    private void CloseOutput()
    {
        var output = _out;
        var device = _device;
        _out = null;
        _device = null;
        _deviceId = null;

        if (output is not null)
        {
            output.PlaybackStopped -= OnPlaybackStopped; // arrêt volontaire : pas une « perte »
            try { output.Stop(); } catch (Exception ex) { Logger.Error("Arrêt de la sortie audio", ex); }
            try { output.Dispose(); } catch (Exception ex) { Logger.Error("Libération de la sortie audio", ex); }
        }
        try { device?.Dispose(); } catch { /* sans importance */ }
    }

    // Appelé sur le thread audio (ou le thread UI selon le contexte de synchronisation) :
    // on ne fait que mémoriser l'incident, le traitement a lieu dans Poll() sur le thread UI.
    private void OnPlaybackStopped(object? sender, StoppedEventArgs e)
    {
        if (!ReferenceEquals(sender, _out)) return;
        Logger.Error("La sortie audio s'est arrêtée", e.Exception);
        Interlocked.Exchange(ref _lostMessage, e.Exception?.Message ?? "La sortie audio s'est arrêtée.");
    }

    // ---------- Lecture ----------

    /// <summary>Démarre la cartouche depuis le début. Retourne null si OK, sinon un message d'erreur.</summary>
    public string? Play(Cart cart, string absolutePath)
    {
        if (_disposed) return "Moteur audio arrêté.";
        if (!OutputAvailable) return "Aucune sortie audio disponible : choisissez une sortie dans le menu Audio.";

        Stop(cart);
        try
        {
            var playback = CartPlayback.Open(absolutePath, cart.Volume);
            _playing[cart] = playback;
            _mixer.AddMixerInput(playback);
            return null;
        }
        catch (Exception ex)
        {
            _playing.Remove(cart);
            Logger.Error($"Lecture impossible : {absolutePath}", ex);
            return $"Lecture impossible : {Path.GetFileName(absolutePath)} ({ex.Message})";
        }
    }

    public void Stop(Cart cart)
    {
        if (_playing.Remove(cart, out var playback)) Release(playback);
    }

    public void StopAll()
    {
        if (_playing.Count == 0) return;
        var all = _playing.Values.ToArray();
        _playing.Clear();
        foreach (var p in all) Release(p);
    }

    private void Release(CartPlayback playback)
    {
        // RemoveMixerInput prend le même verrou que la lecture : au retour, plus aucune lecture
        // de cette cartouche n'est en cours, on peut fermer le fichier.
        try { _mixer.RemoveMixerInput(playback); } catch (Exception ex) { Logger.Error("Retrait d'une cartouche du mixeur", ex); }
        playback.Close();
    }

    public bool IsPlaying(Cart cart) => _playing.TryGetValue(cart, out var p) && !p.Ended;

    public bool TryGetProgress(Cart cart, out CartProgress progress)
    {
        if (_playing.TryGetValue(cart, out var p) && !p.Ended)
        {
            progress = new CartProgress(p.Elapsed, p.Total);
            return true;
        }
        progress = default;
        return false;
    }

    public void SetCartVolume(Cart cart, int percent)
    {
        if (_playing.TryGetValue(cart, out var p)) p.SetVolume(percent);
    }

    /// <summary>
    /// À appeler régulièrement depuis le thread UI (timer ~50 ms) : libère les cartouches terminées,
    /// signale les erreurs de lecture et la perte de la sortie audio.
    /// </summary>
    public void Poll()
    {
        if (_disposed) return;

        var lost = Interlocked.Exchange(ref _lostMessage, null);
        if (lost is not null)
        {
            StopAll();
            CloseOutput();
            OutputLost?.Invoke(lost);
        }

        List<Cart>? finished = null;
        foreach (var (cart, playback) in _playing)
            if (playback.Ended) (finished ??= new List<Cart>()).Add(cart);
        if (finished is null) return;

        foreach (var cart in finished)
        {
            var playback = _playing[cart];
            _playing.Remove(cart);
            Release(playback);
            if (playback.Error is not null) PlaybackFailed?.Invoke(cart, playback.Error);
        }
    }

    /// <summary>Ouvre le fichier pour lire sa durée. Lève une exception s'il est illisible.</summary>
    public static TimeSpan ProbeDuration(string path)
    {
        using var reader = new AudioFileReader(path);
        if (reader.Length <= 0) throw new InvalidDataException("Fichier audio vide.");
        return reader.TotalTime;
    }

    /// <summary>Arrête les cartouches et ferme la sortie (le moteur reste utilisable avec OpenOutput).</summary>
    public void CloseOutputDevice()
    {
        StopAll();
        CloseOutput();
    }

    public void Dispose()
    {
        if (_disposed) return;
        StopAll();
        CloseOutput();
        _disposed = true;
    }
}
