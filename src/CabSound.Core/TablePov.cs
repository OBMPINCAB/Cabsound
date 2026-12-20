using System.Globalization;

namespace CabSound.Core;

/// <summary>A table's playfield size in VPX units.</summary>
public sealed record PlayfieldSize(float Width, float Height);

/// <summary>Gives a table another table's cabinet view (window mode), adjusted to its own playfield size.</summary>
public static class TablePov
{
    private const float MinScale = 0.5f, MaxScale = 1.5f; // VPX's limits

    private static readonly (string Section, string Key)[] Keys =
    [
        .. new[] { "ScreenPlayerX", "ScreenPlayerY", "ScreenPlayerZ", "ScreenWidth", "ScreenHeight", "ScreenInclination", "CabinetAutofitMode", "CabinetAutofitPos" }
            .Select(k => ("Player", k)),
        .. new[] { "Mode", "ScaleX", "ScaleY", "ScaleZ", "PlayerX", "PlayerY", "PlayerZ", "LookAt", "Rotation", "FOV", "Layback", "HOfs", "VOfs", "WindowTop", "WindowBot" }
            .Select(k => ("TableOverride", "ViewCab" + k)),
    ];

    /// <summary>The table's .ini text with the reference's view; what the reference leaves to the cabinet's settings is left out here too.</summary>
    public static string Apply(string referenceIni, PlayfieldSize reference, string tableIni, PlayfieldSize table)
    {
        var lines = tableIni.Split('\n').Select(l => l.TrimEnd('\r')).ToList();
        while (lines.Count > 0 && lines[^1] == "") lines.RemoveAt(lines.Count - 1);
        foreach (var (section, key) in Keys)
        {
            var value = Get(referenceIni.Split('\n').Select(l => l.TrimEnd('\r')).ToList(), section, key);
            if (value is not null && key == "ViewCabScaleX") value = Scale(value, reference.Width / table.Width);
            if (value is not null && key == "ViewCabScaleY") value = Scale(value, reference.Height / table.Height);
            Set(lines, section, key, value);
        }
        return string.Join("\r\n", lines) + "\r\n";
    }

    private static string Scale(string value, float factor)
    {
        if (factor == 1f) return value;
        var scaled = Math.Clamp(double.Parse(value, CultureInfo.InvariantCulture) * factor, MinScale, MaxScale);
        return scaled.ToString("0.000000", CultureInfo.InvariantCulture);
    }

    private static string? Get(List<string> lines, string section, string key) =>
        Find(lines, section, key) is var i and >= 0 && lines[i][(lines[i].IndexOf('=') + 1)..].Trim() is { Length: > 0 } v ? v : null;

    private static void Set(List<string> lines, string section, string key, string? value)
    {
        var at = Find(lines, section, key);
        if (value is null) { if (at >= 0) lines.RemoveAt(at); }
        else if (at >= 0) lines[at] = $"{key} = {value}";
        else
        {
            var header = lines.FindIndex(l => l.Trim().Equals($"[{section}]", StringComparison.OrdinalIgnoreCase));
            if (header < 0) { lines.Add($"[{section}]"); header = lines.Count - 1; }
            lines.Insert(EndOf(lines, header), $"{key} = {value}");
        }
    }

    /// <summary>After the section's last line that is not blank.</summary>
    private static int EndOf(List<string> lines, int header)
    {
        var end = lines.FindIndex(header + 1, l => l.TrimStart().StartsWith('['));
        if (end < 0) end = lines.Count;
        while (end > header + 1 && lines[end - 1].Trim() == "") end--;
        return end;
    }

    private static int Find(List<string> lines, string section, string key)
    {
        var inside = false;
        for (var i = 0; i < lines.Count; i++)
        {
            var l = lines[i].Trim();
            if (l.StartsWith('[')) inside = l.Equals($"[{section}]", StringComparison.OrdinalIgnoreCase);
            else if (inside && l.IndexOf('=') is var eq and > 0 && l[..eq].Trim().Equals(key, StringComparison.OrdinalIgnoreCase)) return i;
        }
        return -1;
    }
}
