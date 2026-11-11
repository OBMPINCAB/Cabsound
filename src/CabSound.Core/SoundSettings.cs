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
/// </summary>
public sealed record SoundSettings(
    LowCutMode LowCut = LowCutMode.Original,
    bool Dip250 = true,
    bool JacksSwapped = false,
    bool RattleWarned = false);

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

    /// <summary>Exciters with no low cut, or one under 60 Hz, get deep bass and may rattle.</summary>
    public static bool IsRisky(LowCutGroup group, int? value) => group == LowCutGroup.Exciters && value is < 60;
}
