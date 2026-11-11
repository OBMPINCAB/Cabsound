namespace CabSound.Core;

/// <summary>dB per SSF group. Used for the cabinet calibration and for the levels actually written.</summary>
public readonly record struct GroupLevels(int Backglass, int Rear, int Front, int Sub);

/// <summary>
/// Builds CabSoundSSF.txt for Equalizer APO (same format as PinVol's file).
/// Level per group = cabinet calibration + table offset. SUB is only written when the C/SUB jack
/// is connected. Clipping protection uses a FIXED headroom: every group is lowered by the largest
/// boost any table could reach (calibration + boost limit). Because it doesn't depend on the table's
/// offsets, changing one group never moves the others, and nothing ends up above 0 dB.
/// </summary>
public static class CabSoundIncludeFile
{
    public const string FileName = "CabSoundSSF.txt";

    public static GroupLevels AppliedLevels(TableLevel t, GroupLevels calibration, bool subConnected, int boostLimitDb)
    {
        var headroom = Headroom(t, calibration, subConnected, boostLimitDb);
        return new GroupLevels(calibration.Backglass + t.BackglassDb - headroom, calibration.Rear + t.RearDb - headroom,
            calibration.Front + t.FrontDb - headroom, calibration.Sub + t.SubDb - headroom);
    }

    /// <summary>How far every group is lowered: the largest boost any table could reach (calibration + boost limit).</summary>
    public static int Headroom(TableLevel t, GroupLevels calibration, bool subConnected, int boostLimitDb)
    {
        var possible = subConnected
            ? new[] { calibration.Backglass, calibration.Rear, calibration.Front, calibration.Sub }
            : new[] { calibration.Backglass, calibration.Rear, calibration.Front };
        var totals = new[] { calibration.Backglass + t.BackglassDb, calibration.Rear + t.RearDb, calibration.Front + t.FrontDb };
        var written = subConnected ? [.. totals, calibration.Sub + t.SubDb] : totals;
        // written.Max() only matters for an imported offset beyond the limit
        return Math.Max(0, Math.Max(possible.Max() + boostLimitDb, written.Max()));
    }

    public static string Build(TableLevel t, GroupLevels calibration, bool subConnected, int boostLimitDb)
    {
        var a = AppliedLevels(t, calibration, subConnected, boostLimitDb);
        return "# Updated by CabSound Automatically -- do not edit\r\n" +
               "Stage: post-mix\r\n" +
               $"Channel: L R\r\nPreamp: {a.Backglass} DB\r\n" +
               $"Channel: RL RR\r\nPreamp: {a.Rear} DB\r\n" +
               $"Channel: SL SR\r\nPreamp: {a.Front} DB\r\n" +
               (subConnected ? $"Channel: SUB\r\nPreamp: {a.Sub} DB\r\n" : "");
    }
}
