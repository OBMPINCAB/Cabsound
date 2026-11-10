namespace CabSound.Core;

public readonly record struct GroupLevels(int Backglass, int Rear, int Front, int Sub);

/// <summary>
/// Builds CabSoundSSF.txt for Equalizer APO. Same format as PinVol's file plus a SUB line.
/// Clipping protection: if any group is boosted, every group is lowered by the largest boost,
/// so the balance between groups is kept and no channel ends up above 0 dB.
/// </summary>
public static class CabSoundIncludeFile
{
    public const string FileName = "CabSoundSSF.txt";

    public static GroupLevels AppliedLevels(TableLevel t)
    {
        var headroom = Math.Max(0, new[] { t.BackglassDb, t.RearDb, t.FrontDb, t.SubDb }.Max());
        return new GroupLevels(
            t.BackglassDb - headroom, t.RearDb - headroom, t.FrontDb - headroom, t.SubDb - headroom);
    }

    public static string Build(TableLevel t)
    {
        var a = AppliedLevels(t);
        return "# Updated by CabSound Automatically -- do not edit\r\n" +
               "Stage: post-mix\r\n" +
               $"Channel: L R\r\nPreamp: {a.Backglass} DB\r\n" +
               $"Channel: RL RR\r\nPreamp: {a.Rear} DB\r\n" +
               $"Channel: SL SR\r\nPreamp: {a.Front} DB\r\n" +
               $"Channel: SUB\r\nPreamp: {a.Sub} DB\r\n";
    }
}
