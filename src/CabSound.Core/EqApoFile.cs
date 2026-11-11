using System.Text;

namespace CabSound.Core;

/// <summary>dB per SSF group. Used for the cabinet calibration and for the levels actually written.</summary>
public readonly record struct GroupLevels(int Backglass, int Rear, int Front, int Sub);

/// <summary>
/// Builds CabSound.txt, the one Equalizer APO file CabSound writes (config.txt only includes it).
/// Fixed order: per group the low cut and 250 Hz dip, then the level; the Side/Rear jack swap last,
/// so every line above it names the channels as the tables use them: VPX (SSF standard) sends the
/// player end of the table to RL RR (front exciters) and the backbox end to SL SR (rear exciters).
/// Level per group = cabinet calibration + table offset - headroom. SUB is only written when the
/// C/SUB jack is connected. Clipping protection uses a FIXED headroom: every group is lowered by the
/// largest boost any table could reach (calibration + boost limit). Because it doesn't depend on the
/// table's offsets, changing one group never moves the others, and nothing ends up above 0 dB.
/// </summary>
public static class EqApoFile
{
    public const string FileName = "CabSound.txt";
    public const string JackSwapLine = "Copy: SL=RL SR=RR RL=SL RR=SR";
    public const string DipLine = "Filter: ON PK Fc 250 Hz Gain -2 dB Q 1.0";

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

    public static string Build(TableLevel t, GroupLevels calibration, SoundSettings sound, bool subConnected, int boostLimitDb)
    {
        var a = AppliedLevels(t, calibration, subConnected, boostLimitDb);
        var text = new StringBuilder("# Updated by CabSound Automatically -- do not edit\r\nStage: post-mix\r\n");

        void Group(string channels, LowCutGroup group, int? tableCut, int levelDb)
        {
            text.Append($"Channel: {channels}\r\n");
            foreach (var hz in LowCuts(sound.LowCut, group, tableCut)) text.Append($"Filter: ON HP Fc {hz} Hz\r\n");
            if (sound.Dip250) text.Append(DipLine + "\r\n");
            text.Append($"Preamp: {levelDb} dB\r\n");
        }

        Group("L R", LowCutGroup.Backbox, t.BackboxLowCut, a.Backglass);
        Group("RL RR", LowCutGroup.Exciters, t.ExciterLowCut, a.Front);
        Group("SL SR", LowCutGroup.Exciters, t.ExciterLowCut, a.Rear);
        if (subConnected) text.Append($"Channel: SUB\r\nPreamp: {a.Sub} dB\r\n");
        if (sound.JacksSwapped) text.Append("Channel: all\r\n" + JackSwapLine + "\r\n");
        return text.ToString();
    }

    /// <summary>The low-cut frequencies written for a group, one filter line each: the table's choice, else the cabinet's.</summary>
    public static int[] LowCuts(LowCutMode mode, LowCutGroup group, int? tableCut) => tableCut switch
    {
        0 => [],
        { } hz => [hz],
        null when mode == LowCutMode.Original => [90, 90],
        null => group == LowCutGroup.Backbox ? [40] : [60],
    };
}
