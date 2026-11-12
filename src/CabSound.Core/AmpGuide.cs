namespace CabSound.Core;

/// <summary>
/// The "Re-balance the amp" guide: plain numbered steps, by ear. The knob names are the ones on the
/// owner's SSF amp, left to right: Master, Speaker (backbox), Back volume (rear exciters), Front volume
/// (front exciters), Shaker volume, Shaker freq, Sub volume, Sub freq.
/// </summary>
public static class AmpGuide
{
    public const string Offer = "Everything is 3 dB quieter now, to make room for bigger boosts. Time to re-balance the amp:";

    /// <summary>A group counts as "far below" the others from this many dB under the highest one.</summary>
    public const int FarBelowDb = 6;

    public static IReadOnlyList<string> Steps(GroupLevels calibration) =>
    [
        "Start a table you know well. In CabSound: preset Default, the table's own adjustments at 0, table volume 100.",
        "Master: leave it where it is. It moves everything together; use it last, only if the whole cabinet is " +
            "too quiet or too loud after the other steps.",
        "Speaker (backbox): set voices and music as loud as you ever want them.",
        "Front volume (front exciters): flippers and slingshots should sound right against the backbox.",
        "Back volume (rear exciters): bumpers and the top of the playfield should match the front. A ball rolling up " +
            "the playfield should not get louder or quieter.",
        "Sub volume, then Shaker volume: full, but no rattle. Leave Sub freq and Shaker freq alone unless the sub " +
            "sounds boomy (turn Sub freq down) or the shaker buzzes instead of thumps (turn Shaker freq down). " +
            "A lower low cut in the preset gives sub and shaker more.",
        "Check two more tables, one quiet and one loud. Fix differences with table volume, not with the amp.",
        RuleOfThumb(calibration),
    ];

    /// <summary>The last step, with the cabinet's own calibration numbers.</summary>
    private static string RuleOfThumb(GroupLevels c)
    {
        const string limits = " If most tables sit at -10 or +6 on one group, fix it on that group's knob instead.";
        (string Name, string Knob, int Db)[] groups =
        [
            ("backbox", "Speaker", c.Backglass), ("rear exciters", "Back volume", c.Rear), ("front exciters", "Front volume", c.Front),
        ];
        var low = groups.MinBy(g => g.Db);
        var high = groups.Max(g => g.Db);
        if (high - low.Db < FarBelowDb) return "Your calibration is already even, so nothing to fix here." + limits;
        return $"Your calibration has {low.Name} {low.Db:+0;-0;0} against {high:+0;-0;0} for the loudest group. " +
               $"Turn {low.Knob} down on the amp and raise the {low.Name} calibration to match by ear: " +
               "CabSound then cuts less in software, which means less noise." + limits;
    }
}
