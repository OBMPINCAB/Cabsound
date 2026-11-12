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
/// LowCut / BackboxCut / ExciterCut = the cabinet-wide low cut from before presets (BackboxCut / ExciterCut
/// in Hz, 0 = off, null = follow LowCut). Low cuts live in the presets now; these are only read once, to
/// make the first preset (PresetMigration), and are no longer written into CabSound.txt.
/// </summary>
public sealed record SoundSettings(
    LowCutMode LowCut = LowCutMode.Original,
    bool Dip250 = true,
    bool JacksSwapped = false,
    bool RattleWarned = false,
    int? BackboxCut = null,
    int? ExciterCut = null);

/// <summary>A table's low-cut choices: null = the preset's cut, 0 = off, else the frequency in Hz.</summary>
public static class LowCutChoices
{
    public static readonly IReadOnlyList<int?> All = [null, 0, 40, 60, 90, 120];

    /// <summary>The next (+1) or previous (-1) choice; stops at the ends.</summary>
    public static int? Step(int? current, int direction)
    {
        var rank = current ?? -1; // the preset's cut sorts first
        var next = direction > 0
            ? All.FirstOrDefault(c => (c ?? -1) > rank, All[^1])
            : All.LastOrDefault(c => (c ?? -1) < rank, All[0]);
        return next;
    }

    public static string Label(int? value) => value switch
    {
        null => "Preset's cut",
        0 => "Off",
        _ => $"{value} Hz",
    };

    /// <summary>
    /// A preset's choices, least bass first; null = the two original 90 Hz cuts. 150 and 50 Hz are
    /// preset-only (a table's own list doesn't have them): 150 = cleaner, less boom; 50 = between 60 and 40.
    /// </summary>
    public static readonly IReadOnlyList<int?> CabinetChoices = [null, 150, 120, 90, 60, 50, 40, 0];

    public static string CabinetLabel(int? value) => value switch
    {
        null => "Two 90 Hz cuts (original)",
        0 => "Off",
        _ => $"{value} Hz",
    };

    /// <summary>
    /// The cabinet's OLD low cut for a group (before presets), as one of CabinetChoices; Gentle counts as
    /// 40 / 60 Hz. Only read to make the first preset (PresetMigration, SwitchOver).
    /// </summary>
    public static int? Cabinet(SoundSettings sound, LowCutGroup group) =>
        (group == LowCutGroup.Backbox ? sound.BackboxCut : sound.ExciterCut)
        ?? (sound.LowCut == LowCutMode.Original ? null : group == LowCutGroup.Backbox ? 40 : 60);

    /// <summary>A table's low cut in words: its own cut, or "Preset's cut" with what that is right now.</summary>
    public static string TableLabel(Preset preset, LowCutGroup group, int? tableCut) =>
        tableCut is not null ? Label(tableCut) : OfPreset(preset, group) switch
        {
            null => "Preset's cut (2× 90 Hz)",
            var cut => $"Preset's cut ({Label(cut)})",
        };

    /// <summary>Is the cut a table really gets risky? A table without its own cut gets its preset's.</summary>
    public static bool IsRisky(Preset preset, LowCutGroup group, int? tableCut, ExciterLimit? limit) =>
        IsRisky(group, tableCut ?? OfPreset(preset, group), limit);

    private static int? OfPreset(Preset preset, LowCutGroup group) =>
        group == LowCutGroup.Backbox ? preset.BackboxCut : preset.ExciterCut;

    /// <summary>
    /// How a table's level adds up: its preset plus this table's own adjustment, stopped at the limits
    /// (then marked "(limit)": that is what is really used).
    /// </summary>
    public static string LevelSum(int presetDb, int tableDb, int cutLimitDb, int boostLimitDb)
    {
        var sum = Math.Clamp(presetDb + tableDb, -cutLimitDb, boostLimitDb);
        var atLimit = sum <= -cutLimitDb || sum >= boostLimitDb;
        return $"preset {presetDb:+0;-0;0}, table {tableDb:+0;-0;0} = {sum:+0;-0;0} dB{(atLimit ? " (limit)" : "")}";
    }

    /// <summary>
    /// The cabinet choices from the most protective cut (least bass to the exciters) to the most open.
    /// The limit check walks this order; "more open than the limit" is read from it.
    /// </summary>
    public static readonly IReadOnlyList<int?> ProtectiveOrder = [150, 120, null, 90, 60, 50, 40, 0];

    /// <summary>
    /// May the exciters rattle with this cut (null = two 90 Hz cuts)? With a measured limit: when the cut is
    /// more open than the limit. Without one (or for a cut that is no choice): no low cut, or one under 60 Hz.
    /// </summary>
    public static bool IsRisky(LowCutGroup group, int? value, ExciterLimit? limit)
    {
        if (group != LowCutGroup.Exciters) return false;
        var rank = Rank(value);
        return limit is null || rank < 0 ? value is < 60 : rank > Rank(limit.Cut);
    }

    private static int Rank(int? cut) => ProtectiveOrder.ToList().IndexOf(cut);
}
