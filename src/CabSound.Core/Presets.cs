namespace CabSound.Core;

/// <summary>
/// One of the six presets a table can follow: a name, a level per group in dB and a low cut per group
/// (null = two 90 Hz cuts, 0 = off, else Hz). A table's own adjustment is added on top (see PresetLevels).
/// </summary>
public sealed record Preset(string Name, int BackboxDb = 0, int FrontDb = 0, int RearDb = 0, int? BackboxCut = null, int? ExciterCut = null);

/// <summary>A preset value the window changes.</summary>
public enum PresetField { Backbox, Front, Rear, BackboxCut, ExciterCut }

/// <summary>The fixed list of six presets: defaults, and repair of a saved list.</summary>
public static class Presets
{
    public const int Count = 6;
    public const int MaxNameLength = 24;

    /// <summary>"Default" and "Preset 2" … "Preset 6": levels 0, all with these low cuts.</summary>
    public static List<Preset> Defaults(int? backboxCut, int? exciterCut) =>
        [.. Enumerable.Range(0, Count).Select(i => new Preset(Named(null, i), 0, 0, 0, backboxCut, exciterCut))];

    /// <summary>A saved list made usable: always six, every name usable. Missing ones are copies of the first.</summary>
    public static List<Preset> Normalize(IReadOnlyList<Preset>? saved, int? backboxCut, int? exciterCut)
    {
        if (saved is null || saved.Count == 0) return Defaults(backboxCut, exciterCut);
        return [.. Enumerable.Range(0, Count).Select(i =>
            i < saved.Count ? saved[i] with { Name = Named(saved[i].Name, i) } : saved[0] with { Name = Named(null, i) })];
    }

    /// <summary>A name that can be shown: trimmed, at most 24 characters, never empty.</summary>
    public static string Named(string? name, int index)
    {
        var text = (name ?? "").Trim();
        if (text.Length == 0) return index == 0 ? "Default" : $"Preset {index + 1}";
        return text.Length <= MaxNameLength ? text : text[..MaxNameLength].TrimEnd();
    }

    /// <summary>A saved preset number made usable: outside the six = the first.</summary>
    public static int Index(int saved) => saved is >= 0 and < Count ? saved : 0;
}
