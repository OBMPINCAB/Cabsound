namespace CabSound.Core;

/// <summary>
/// What should sound now in a calibration window, and the software state for it: the channels that play
/// (7.1 order), level noise or low noise, the trial levels and the exciter low cut written for it.
/// Compared by value (the channels one by one), so "the same play again" does not restart the noise.
/// </summary>
public sealed record CalibrationPlay(int[] Channels, bool LowNoise, GroupLevels Trial, int? ExciterCut)
{
    public bool Equals(CalibrationPlay? other) =>
        other is not null && Channels.SequenceEqual(other.Channels) && LowNoise == other.LowNoise
        && Trial == other.Trial && ExciterCut == other.ExciterCut;

    public override int GetHashCode() =>
        HashCode.Combine(Channels.Aggregate(17, (hash, ch) => hash * 31 + ch), LowNoise, Trial, ExciterCut);
}
