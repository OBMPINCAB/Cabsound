namespace CabSound.Core;

/// <summary>
/// What a table really gets: its preset plus its own adjustment, held within the limits, and the low cut
/// (the table's own, else the preset's). The stored table row is never changed by this.
/// </summary>
public static class PresetLevels
{
    /// <summary>
    /// The table with preset and own adjustment added up (limited to -cut … +boost) and the low cuts filled in.
    /// In the result a null low cut means two 90 Hz cuts. This is what EqApoFile writes.
    /// </summary>
    public static TableLevel Effective(TableLevel table, Preset preset, int cutLimitDb, int boostLimitDb)
    {
        int Sum(SsfGroup group) => Math.Clamp(Total(table, preset, group), -cutLimitDb, boostLimitDb);
        return table with
        {
            BackglassDb = Sum(SsfGroup.Backglass), FrontDb = Sum(SsfGroup.Front), RearDb = Sum(SsfGroup.Rear),
            BackboxLowCut = table.BackboxLowCut ?? preset.BackboxCut,
            ExciterLowCut = table.ExciterLowCut ?? preset.ExciterCut,
        };
    }

    /// <summary>Preset plus own adjustment has reached (or passed) a limit for this group.</summary>
    public static bool AtLimit(TableLevel table, Preset preset, SsfGroup group, int cutLimitDb, int boostLimitDb)
    {
        if (group == SsfGroup.Sub) return false;
        var total = Total(table, preset, group);
        return total <= -cutLimitDb || total >= boostLimitDb;
    }

    public static int PresetDb(Preset preset, SsfGroup group) => group switch
    {
        SsfGroup.Backglass => preset.BackboxDb,
        SsfGroup.Front => preset.FrontDb,
        SsfGroup.Rear => preset.RearDb,
        _ => 0,
    };

    private static int Total(TableLevel table, Preset preset, SsfGroup group) => PresetDb(preset, group) + group switch
    {
        SsfGroup.Backglass => table.BackglassDb,
        SsfGroup.Front => table.FrontDb,
        SsfGroup.Rear => table.RearDb,
        _ => table.SubDb,
    };
}
