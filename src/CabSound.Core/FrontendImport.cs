using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace CabSound.Core;

/// <summary>Popper media and playlists for VPX 10.9's own launcher (docs/Frontend.md, FileLayout.md of 10.9).</summary>
public static class FrontendImport
{
    /// <summary>Popper media folder -> the launcher's media type. Loading is left out: the launcher does not show it.</summary>
    private static readonly Dictionary<string, string> Types = new(StringComparer.OrdinalIgnoreCase)
    {
        ["PlayField"] = "Playfield", ["BackGlass"] = "Backglass", ["Menu"] = "FullDMD", ["DMD"] = "DMD", ["Topper"] = "Topper",
        ["Wheel"] = "Wheel", ["GameHelp"] = "GameHelp", ["GameInfo"] = "GameInfo", ["Audio"] = "Audio", ["AudioLaunch"] = "AudioLaunch",
    };

    private static readonly string[] Extensions =
        [".png", ".apng", ".jpg", ".jpeg", ".webp", ".gif", ".mp4", ".mkv", ".webm", ".avi", ".mov", ".f4v", ".mp3", ".ogg", ".wav", ".flac"];

    private static readonly string[] AutomaticPlaylists = ["Home", "All Tables", "Just Added", "Random", "Favorites"];

    private static readonly Regex MakerAndYear = new(@"\(([^()]*?)\s*\b(\d{4})\)");
    private static readonly Regex Version = new(@"[_ ]v?\d+(\.\d+)+\w*$", RegexOptions.IgnoreCase);
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>Where a Popper media file goes in the table's folder, or null if it isn't this table's or isn't shown.</summary>
    public static string? MediaTarget(string folder, string file, string table) =>
        Types.TryGetValue(folder, out var type)
        && Path.GetFileNameWithoutExtension(file).Equals(table, StringComparison.OrdinalIgnoreCase)
        && Extensions.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase)
            ? $@"medias\({type}) {table}{Path.GetExtension(file)}"
            : null;

    /// <summary>Title, manufacturer and year from a name like "Attack from Mars (Bally 1995) LW 2.02" (0 = no year).</summary>
    public static (string Title, string Manufacturer, int Year) Describe(string table)
    {
        var paren = table.IndexOf('(');
        var title = Version.Replace((paren > 0 ? table[..paren] : table).Trim(), "").Replace('_', ' ').Trim();
        return MakerAndYear.Match(table) is { Success: true } m
            ? (title, m.Groups[1].Value.Trim(), int.Parse(m.Groups[2].Value))
            : (title, "", 0);
    }

    public static IReadOnlyList<string> Tags(IEnumerable<string> playlists) =>
        playlists.Where(p => !AutomaticPlaylists.Contains(p, StringComparer.OrdinalIgnoreCase)).ToList();

    /// <summary>The table's .info file.</summary>
    public static string InfoJson(string table, IReadOnlyList<string> tags)
    {
        var (title, manufacturer, year) = Describe(table);
        var info = new JsonObject { ["Title"] = title };
        if (manufacturer != "") info["Manufacturer"] = manufacturer;
        if (year > 0) info["Year"] = year;
        var user = new JsonObject { ["Tags"] = new JsonArray(tags.Select(t => (JsonNode)JsonValue.Create(t)!).ToArray()) };
        return new JsonObject { ["Info"] = info, ["User"] = user }.ToJsonString(Json);
    }
}
