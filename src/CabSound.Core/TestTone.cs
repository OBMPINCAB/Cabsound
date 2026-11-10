namespace CabSound.Core;

/// <summary>Card outputs a test tone can go to (one amp input pair each).</summary>
public enum ToneTarget { Backbox, FrontExciters, RearExciters }

/// <summary>
/// Sine tone on one channel pair of a multichannel device, for the bass routing test.
/// Interleaved float samples (same shape as NAudio's ISampleProvider.Read). Fades in over
/// 100 ms so exciters don't thump; levels above -6 dBFS are refused.
/// </summary>
public sealed class TestTone
{
    public const double MaxLevelDb = -6;
    const double FadeSeconds = 0.1;

    private readonly int _sampleRate, _channels;
    private readonly int[] _active;
    private readonly double _frequency, _amplitude;
    private long _frame;

    public TestTone(int sampleRate, int channels, ToneTarget target, double frequencyHz, double levelDb)
    {
        if (levelDb > MaxLevelDb) throw new ArgumentOutOfRangeException(nameof(levelDb), $"Max is {MaxLevelDb} dBFS");
        _active = ChannelsFor(target);
        if (channels <= _active.Max()) throw new ArgumentException($"Device has {channels} channels; {target} needs 8 (7.1)");
        _sampleRate = sampleRate;
        _channels = channels;
        _frequency = frequencyHz;
        _amplitude = Math.Pow(10, levelDb / 20);
    }

    /// <summary>Channel indexes in 7.1 order (FL FR FC LFE BL BR SL SR).</summary>
    public static int[] ChannelsFor(ToneTarget target) => target switch
    {
        ToneTarget.Backbox => [0, 1],
        ToneTarget.RearExciters => [4, 5],
        ToneTarget.FrontExciters => [6, 7],
        _ => throw new ArgumentOutOfRangeException(nameof(target))
    };

    public int Read(float[] buffer, int offset, int count)
    {
        var frames = count / _channels;
        Array.Clear(buffer, offset, frames * _channels);
        for (var f = 0; f < frames; f++, _frame++)
        {
            var fade = Math.Min(1.0, _frame / (FadeSeconds * _sampleRate));
            var sample = (float)(_amplitude * fade * Math.Sin(2 * Math.PI * _frequency * _frame / _sampleRate));
            foreach (var ch in _active) buffer[offset + f * _channels + ch] = sample;
        }
        return frames * _channels;
    }
}
