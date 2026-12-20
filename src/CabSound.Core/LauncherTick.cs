namespace CabSound.Core;

/// <summary>
/// The light tick for flipper presses in VPX 10.9's launcher: a 3 kHz click that dies away in 12 ms (high
/// enough not to drive the amp's sub/shaker). Silence until <see cref="Trigger"/>; each speaker has its own
/// tick, and triggering again restarts it. Interleaved float samples like <see cref="TestTone.Read"/>.
/// Trigger (input thread) and Read (audio thread) may run at the same time.
/// </summary>
public sealed class LauncherTick
{
    public const int DefaultDb = -24;
    public static IReadOnlyList<int> LevelChoices { get; } = [-36, -30, -24, -18, -12];

    const double Hz = 3000, DecaySeconds = 0.002, LengthSeconds = 0.012;

    private readonly object _lock = new();
    private readonly int _sampleRate, _channels, _length;
    private readonly double _amplitude;
    private readonly int[] _position; // per channel: frames into the tick, or -1 = idle

    public LauncherTick(int sampleRate, int channels, double levelDb)
    {
        if (levelDb > TestTone.MaxLevelDb) throw new ArgumentOutOfRangeException(nameof(levelDb), $"Max is {TestTone.MaxLevelDb} dBFS");
        if (channels < 8) throw new ArgumentException($"Device has {channels} channels; this needs 8 (7.1)");
        _sampleRate = sampleRate;
        _channels = channels;
        _length = (int)(LengthSeconds * sampleRate);
        _amplitude = Math.Pow(10, levelDb / 20);
        _position = Enumerable.Repeat(-1, channels).ToArray();
    }

    public void Trigger(Speaker speaker)
    {
        lock (_lock) _position[Speakers.Channel(speaker)] = 0;
    }

    public int Read(float[] buffer, int offset, int count)
    {
        var frames = count / _channels;
        Array.Clear(buffer, offset, frames * _channels);
        lock (_lock)
        {
            for (var ch = 0; ch < _channels; ch++)
            {
                for (var f = 0; f < frames && _position[ch] >= 0; f++)
                {
                    var t = (double)_position[ch] / _sampleRate;
                    buffer[offset + f * _channels + ch] = (float)(_amplitude * Math.Exp(-t / DecaySeconds) * Math.Sin(2 * Math.PI * Hz * t));
                    if (++_position[ch] >= _length) _position[ch] = -1;
                }
            }
        }
        return frames * _channels;
    }
}
