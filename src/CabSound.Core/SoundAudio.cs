namespace CabSound.Core;

/// <summary>Facts about a sound's audio. PeakDb: loudest sample in dBFS (-infinity = all zeros). Correlation: L vs R
/// (stereo only; -1 = opposite phase, so VPX's L+R nearly cancels). SumClips: L+R goes past full scale (VPX sums L+R).</summary>
public sealed record AudioFacts(double PeakDb, double? Correlation, bool SumClips);

public static class SoundAudio
{
    /// <summary>Facts for 16-bit PCM .wav sounds with 1 or 2 channels; null for anything else (never throws).</summary>
    public static AudioFacts? Facts(VpxSound s)
    {
        if (!s.IsWav || s.Bits != 16 || s.Channels is not (1 or 2)) return null;
        var frameBytes = 2 * s.Channels;
        if (s.Data.Length == 0 || s.Data.Length % frameBytes != 0) return null;

        var frames = s.Data.Length / frameBytes;
        int peak = 0, sumPeak = 0;
        double sl = 0, sr = 0, sll = 0, srr = 0, slr = 0;
        for (var i = 0; i < frames; i++)
        {
            int l = BitConverter.ToInt16(s.Data, i * frameBytes);
            peak = Math.Max(peak, Math.Abs(l));
            if (s.Channels == 1) continue;
            int r = BitConverter.ToInt16(s.Data, i * frameBytes + 2);
            peak = Math.Max(peak, Math.Abs(r));
            sumPeak = Math.Max(sumPeak, Math.Abs(l + r));
            sl += l; sr += r; sll += (double)l * l; srr += (double)r * r; slr += (double)l * r;
        }

        var peakDb = peak == 0 ? double.NegativeInfinity : 20 * Math.Log10(peak / 32768.0);
        if (s.Channels == 1) return new(peakDb, null, false);

        var varL = sll - sl * sl / frames;
        var varR = srr - sr * sr / frames;
        double? correlation = varL <= 0 || varR <= 0 ? null : (slr - sl * sr / frames) / Math.Sqrt(varL * varR);
        return new(peakDb, correlation, sumPeak > 32767);
    }
}
