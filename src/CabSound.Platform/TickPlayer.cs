using CabSound.Core;
using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace CabSound.Platform;

/// <summary>What the launcher tick needs open: the card and the level.</summary>
public sealed record TickWanted(string? CardId, string CardName, int LevelDb);

/// <summary>
/// Keeps the sound card open (WASAPI shared, 30 ms, through Equalizer APO) while VPX 10.9's launcher shows, so a
/// <see cref="Tick"/> plays at once. Opening per press would come late. Nothing here throws: a problem comes back
/// as text. Thread-safe: Sync from the table thread, Tick from the input thread.
/// </summary>
public sealed class TickPlayer : IDisposable
{
    private readonly object _lock = new();
    private TickWanted? _open;
    private WasapiOut? _output;
    private MMDevice? _device;
    private volatile LauncherTick? _tick; // read without the lock: Tick runs in the keyboard hook and must never wait

    /// <summary>
    /// null = close; the same as what is open = nothing; else (re)open for it. Returns null when fine, else why
    /// the card could not be opened.
    /// </summary>
    public string? Sync(TickWanted? wanted)
    {
        lock (_lock)
        {
            if (wanted is not null && wanted == _open) return null;
            Release();
            if (wanted is null) return null;

            MMDevice? device = null;
            WasapiOut? output = null;
            try
            {
                device = AudioDevice.Find(wanted.CardId, wanted.CardName);
                if (device is null) return "Sound card not found";
                var format = device.AudioClient.MixFormat;
                if (SamplePlayback.Problem(format) is { } problem)
                {
                    device.Dispose();
                    return problem;
                }

                var tick = new LauncherTick(format.SampleRate, format.Channels, wanted.LevelDb);
                output = new WasapiOut(device, AudioClientShareMode.Shared, true, 30);
                output.Init(new SampleProvider(tick.Read, format));
                output.PlaybackStopped += OnStopped;
                output.Play();
                (_device, _output, _tick, _open) = (device, output, tick, wanted);
                return null;
            }
            catch (Exception e)
            {
                ReleaseParts(output, device);
                return e.Message;
            }
        }
    }

    /// <summary>Plays a tick on this speaker; nothing when the card isn't open.</summary>
    public void Tick(Speaker speaker) => _tick?.Trigger(speaker);

    public void Dispose()
    {
        lock (_lock) Release();
    }

    private void Release()
    {
        var (output, device) = (_output, _device);
        (_output, _device, _tick, _open) = (null, null, null, null);
        ReleaseParts(output, device);
    }

    private void ReleaseParts(WasapiOut? output, MMDevice? device)
    {
        if (output is not null)
        {
            output.PlaybackStopped -= OnStopped;
            try { output.Stop(); output.Dispose(); }
            catch { /* The card is gone: nothing left to stop */ }
        }
        try { device?.Dispose(); }
        catch { }
    }

    // Card unplugged etc. Raised on NAudio's playback thread (the table thread has no sync context): Stop() here
    // would wait for this very thread. So only forget it; the next Sync releases it from the table thread.
    private void OnStopped(object? sender, StoppedEventArgs e)
    {
        lock (_lock)
            if (ReferenceEquals(sender, _output)) (_tick, _open) = (null, null);
    }
}
