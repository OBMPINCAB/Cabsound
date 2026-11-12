using System.Text.Json.Serialization;

namespace CabSound.Core;

/// <summary>
/// Cabinet-wide low cut. Original = two 90 Hz cuts on backbox and exciters (what config.txt had under
/// PinVol). Gentle = one cut, backbox 40 Hz / exciters 60 Hz, so the amp's sub and shaker get more bass.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<LowCutMode>))]
public enum LowCutMode { Original, Gentle }

/// <summary>The two groups a low cut can be set for. Exciters = front and rear alike.</summary>
public enum LowCutGroup { Backbox, Exciters }

/// <summary>
/// Cabinet-wide sound settings written into CabSound.txt. Dip250 = the -2 dB dip at 250 Hz on backbox
/// and exciters. JacksSwapped = the Windows driver swapped the Side and Rear jacks, so CabSound swaps
/// them back. RattleWarned = the one-time warning about low exciter cuts has been shown.
/// BackboxCut / ExciterCut = the cabinet's own low cut for that group in Hz (0 = off); null = follow
/// LowCut. The amp builds the sub from the backbox channels and the shaker from the exciter channels,
/// so these are the sub and shaker controls.
/// </summary>
public sealed record SoundSettings(
    LowCutMode LowCut = LowCutMode.Original,
    bool Dip250 = true,
    bool JacksSwapped = false,
    bool RattleWarned = false,
    int? BackboxCut = null,
    int? ExciterCut = null);

/// <summary>A table's low-cut choices: null = cabinet default, 0 = off, else the frequency in Hz.</summary>
public static class LowCutChoices
{
    public static readonly IReadOnlyList<int?> All = [null, 0, 40, 60, 90, 120];

    /// <summary>The next (+1) or previous (-1) choice; stops at the ends.</summary>
    public static int? Step(int? current, int direction)
    {
        var rank = current ?? -1; // cabinet default sorts first
        var next = direction > 0
            ? All.FirstOrDefault(c => (c ?? -1) > rank, All[^1])
            : All.LastOrDefault(c => (c ?? -1) < rank, All[0]);
        return next;
    }

    public static string Label(int? value) => value switch
    {
        null => "Cabinet default",
        0 => "Off",
        _ => $"{value} Hz",
    };

    /// <summary>
    /// The cabinet-wide choices, least bass first; null = the two original 90 Hz cuts. 150 and 50 Hz are
    /// cabinet-only (a table's own list doesn't have them): 150 = cleaner, less boom; 50 = between 60 and 40.
    /// </summary>
    public static readonly IReadOnlyList<int?> CabinetChoices = [null, 150, 120, 90, 60, 50, 40, 0];

    public static string CabinetLabel(int? value) => value switch
    {
        null => "Two 90 Hz cuts (original)",
        0 => "Off",
        _ => $"{value} Hz",
    };

    /// <summary>The cabinet's low cut for a group as one of CabinetChoices (the Gentle preset counts as 40 / 60 Hz).</summary>
    public static int? Cabinet(SoundSettings sound, LowCutGroup group) =>
        (group == LowCutGroup.Backbox ? sound.BackboxCut : sound.ExciterCut)
        ?? (sound.LowCut == LowCutMode.Original ? null : group == LowCutGroup.Backbox ? 40 : 60);

    /// <summary>Sets one group's cabinet low cut; the other group keeps what it has now.</summary>
    public static SoundSettings SetCabinet(SoundSettings sound, LowCutGroup group, int? choice)
    {
        var backbox = group == LowCutGroup.Backbox ? choice : Cabinet(sound, LowCutGroup.Backbox);
        var exciters = group == LowCutGroup.Exciters ? choice : Cabinet(sound, LowCutGroup.Exciters);
        return sound with { LowCut = LowCutMode.Original, BackboxCut = backbox, ExciterCut = exciters };
    }

    /// <summary>A table's "Cabinet default" entry, with what that default is right now.</summary>
    public static string DefaultLabel(SoundSettings sound, LowCutGroup group) => Cabinet(sound, group) switch
    {
        null => "Cabinet default (2× 90 Hz)",
        var cut => $"Cabinet default ({Label(cut)})",
    };

    /// <summary>A table's low cut in words: its own cut, or the cabinet default with what that is right now.</summary>
    public static string TableLabel(SoundSettings sound, LowCutGroup group, int? tableCut) =>
        tableCut is null ? DefaultLabel(sound, group) : Label(tableCut);

    /// <summary>Is the cut a table really gets risky? A table on the cabinet default gets the cabinet's cut.</summary>
    public static bool IsRisky(SoundSettings sound, LowCutGroup group, int? tableCut) =>
        IsRisky(group, tableCut ?? Cabinet(sound, group));

    /// <summary>How a table's level adds up: the cabinet balance plus this table's own change.</summary>
    public static string LevelSum(int cabinetDb, int tableDb) =>
        $"cabinet {cabinetDb:+0;-0;0}, table {tableDb:+0;-0;0} = {cabinetDb + tableDb:+0;-0;0} dB";

    /// <summary>Exciters with no low cut, or one under 60 Hz, get deep bass and may rattle.</summary>
    public static bool IsRisky(LowCutGroup group, int? value) => group == LowCutGroup.Exciters && value is < 60;
}
