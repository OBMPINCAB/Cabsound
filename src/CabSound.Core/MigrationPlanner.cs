using System.Text.RegularExpressions;

namespace CabSound.Core;

public enum MigrationKind { Table, Rom, Alias, Nvram, Cfg, AltSound, AltColor, Pup, Dmd, Music, User }

/// <summary>A file or folder in a source folder.</summary>
public sealed record SourceEntry(string Name, bool IsFolder);

/// <summary>One copy: the name in the source folder of its kind, and where it goes inside the table's new folder.</summary>
public sealed record MigrationItem(MigrationKind Kind, string Source, string Target, bool IsFolder);

public sealed record TableMigration(string Table, IReadOnlyList<MigrationItem> Items, IReadOnlyList<string> Flags);

/// <summary>What the 10.8 folders hold (names only).</summary>
public sealed record MigrationSource
{
    public IReadOnlyList<string> TableFiles { get; init; } = [];
    public IReadOnlyList<string> TableFolders { get; init; } = [];
    public IReadOnlyList<SourceEntry> Roms { get; init; } = [];
    public IReadOnlyList<string> Nvram { get; init; } = [];
    public IReadOnlyList<string> Cfg { get; init; } = [];
    public IReadOnlyList<string> AltSound { get; init; } = [];
    public IReadOnlyList<string> AltColor { get; init; } = [];
    public IReadOnlyList<string> PupPacks { get; init; } = [];
    public IReadOnlyList<string> EmptyPupPacks { get; init; } = [];
    public IReadOnlyList<SourceEntry> Music { get; init; } = [];
    public IReadOnlyList<string> UserFiles { get; init; } = [];
    public IReadOnlyDictionary<string, string> Aliases { get; init; } = new Dictionary<string, string>();
}

/// <summary>Plans one table's VPX 10.9 folder (docs/vpx-109-migration-plan.md). Decides only; copies nothing.</summary>
public static class MigrationPlanner
{
    private static readonly string[] TableExtensions = [".vpx", ".vbs", ".ini", ".directb2s", ".B2SPro"];
    private static readonly string[] NotDmdFolders =
        ["cache", "user", "plugins", "Plugins64", "Manuals", "pupBackups", "B2STools", "ScreenResTemplates"];

    /// <summary>Script objects the 10.9 plugins do not replace.</summary>
    private static readonly string[] RiskyObjects = ["PUPDMDControl.", "VPinSPA.", "VPROC.", "vpx_bcp_controller."];

    public static TableMigration Plan(string table, MigrationScript? script, MigrationSource source)
    {
        var items = new List<MigrationItem>();
        var flags = new List<string>();
        void Add(MigrationKind kind, string folder, string name, bool isFolder = false) =>
            items.Add(new MigrationItem(kind, name, Path.Combine(folder, name), isFolder));

        foreach (var ext in TableExtensions)
            foreach (var f in source.TableFiles.Where(f => Eq(f, table + ext))) Add(MigrationKind.Table, "", f);

        if (script is null) return new TableMigration(table, items, ["script not readable"]);

        var roms = RealNames(script.Roms, source.Aliases);
        var names = script.Roms.Concat(roms).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var fileNames = script.Literals.Select(l => Segments(l).LastOrDefault() ?? "").ToList();

        foreach (var f in source.TableFiles.Where(f => (fileNames.Any(n => Eq(n, f)) || Has(RomSettings(names), f)) && !Eq(Path.GetExtension(f), ".vpx")
                     && !items.Any(i => Eq(i.Source, f))))
            Add(MigrationKind.Table, "", f);

        foreach (var r in source.Roms.Where(r => r.IsFolder ? IsRomFolder(r.Name, roms, source) : IsRomZip(r.Name, roms)))
            Add(MigrationKind.Rom, @"pinmame\roms", r.Name, r.IsFolder);
        if (script.Roms.Any(source.Aliases.ContainsKey))
            items.Add(new MigrationItem(MigrationKind.Alias, "VPMAlias.txt", @"pinmame\alias.txt", false));
        foreach (var f in source.Nvram.Where(f => names.Any(n => Eq(f, n + ".nv")))) Add(MigrationKind.Nvram, @"pinmame\nvram", f);
        foreach (var f in source.Cfg.Where(f => names.Any(n => Eq(f, n + ".cfg")))) Add(MigrationKind.Cfg, @"pinmame\cfg", f);
        foreach (var f in source.AltSound.Where(f => Has(names, f))) Add(MigrationKind.AltSound, @"pinmame\altsound", f, true);
        foreach (var f in source.AltColor.Where(f => Has(names, f))) Add(MigrationKind.AltColor, @"pinmame\altcolor", f, true);
        foreach (var f in source.PupPacks.Where(f => !Has(source.EmptyPupPacks, f) && (Has(names, f) || Has(script.Packs, f)))) Add(MigrationKind.Pup, "pupvideos", f, true);

        foreach (var f in source.TableFolders.Where(f => !Has(NotDmdFolders, f) && IsDmdFolder(f, script))) Add(MigrationKind.Dmd, "", f, true);
        foreach (var m in source.Music.Where(m => IsMusic(m, script, names))) Add(MigrationKind.Music, "music", m.Name, m.IsFolder);
        foreach (var f in source.UserFiles.Where(f => IsUserFile(f, fileNames, names, script.SavesValues))) Add(MigrationKind.User, "user", f);

        if (script.NeedsRom)
        {
            if (roms.Count == 0) flags.Add("needs a ROM but no cGameName found");
            flags.AddRange(roms.Where(n => !source.Roms.Any(r => Eq(r.Name, r.IsFolder ? n : n + ".zip"))).Select(n => "ROM not found: " + n));
        }
        if (script.Roms.Count > 1) flags.Add("several ROM names: " + string.Join(", ", script.Roms));
        flags.AddRange(script.Packs.Where(p => !Has(source.PupPacks, p)).Select(p => "PuP pack not found: " + p));
        flags.AddRange(script.Packs.Where(p => Has(source.EmptyPupPacks, p)).Select(p => "PuP pack is empty: " + p));
        flags.AddRange(DmdNames(script).Where(d => !Has(source.TableFolders, d)).Select(d => "DMD folder not found: " + d));
        flags.AddRange(script.ComObjects.Where(c => RiskyObjects.Any(r => c.StartsWith(r, StringComparison.OrdinalIgnoreCase))).Select(c => "uses " + c));
        flags.AddRange(script.FixedPaths.Select(p => "fixed path: " + p));
        return new TableMigration(table, items, flags);
    }

    /// <summary>VPMAlias.txt: "alias,rom" per line, # = comment.</summary>
    public static Dictionary<string, string> ParseAliases(string text)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in text.Split('\n').Select(l => l.Trim()).Where(l => !l.StartsWith('#')))
        {
            var parts = line.Split(',');
            if (parts.Length == 2 && parts[0].Trim() != "" && parts[1].Trim() != "") result[parts[0].Trim()] = parts[1].Trim();
        }
        return result;
    }

    /// <summary>Backglasses, scripts and settings that carry no table's name.</summary>
    public static List<string> Unmatched(IReadOnlyList<string> tableFiles)
    {
        var tables = tableFiles.Where(f => Eq(Path.GetExtension(f), ".vpx")).Select(Path.GetFileNameWithoutExtension).OfType<string>().ToList();
        return tableFiles.Where(f => Has([".directb2s", ".vbs", ".ini"], Path.GetExtension(f)) && !Has(tables, Path.GetFileNameWithoutExtension(f))).ToList();
    }

    private static List<string> RealNames(IEnumerable<string> roms, IReadOnlyDictionary<string, string> aliases) =>
        roms.Select(r => aliases.TryGetValue(r, out var real) ? real : r).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

    // A clone's zip needs its parent's zip, and nothing here says which one that is: take the family (name up to "_").
    private static bool IsRomZip(string file, IReadOnlyList<string> roms) =>
        Eq(Path.GetExtension(file), ".zip") && roms.Any(r => Eq(Family(r), Family(Path.GetFileNameWithoutExtension(file))));

    private static string Family(string rom) => rom.Split('_')[0];

    private static bool IsRomFolder(string folder, IReadOnlyList<string> roms, MigrationSource source) =>
        Has(roms, folder) && !source.Roms.Any(r => !r.IsFolder && Eq(r.Name, folder + ".zip"));

    // The GLF framework keeps its settings in "<game name>_glf.ini" next to the table.
    private static IEnumerable<string> RomSettings(IEnumerable<string> names) => names.Select(n => n + "_glf.ini");

    private static IEnumerable<string> DmdNames(MigrationScript script) =>
        script.Literals.Except(script.ComObjects).Select(l => Segments(l).LastOrDefault() ?? "").Where(s => Regex.IsMatch(s, @"^.+.(Ultra|Flex)DMD$", RegexOptions.IgnoreCase)).Distinct(StringComparer.OrdinalIgnoreCase);

    private static bool IsDmdFolder(string folder, MigrationScript script) =>
        script.Literals.Any(l => Segments(l).Any(s => Eq(s, folder)))
        || Regex.Match(folder, @"^(.+)(\.(?:Ultra|Flex)DMD)$", RegexOptions.IgnoreCase) is { Success: true } m
        && Has(script.Literals, m.Groups[1].Value) && Has(script.Literals, m.Groups[2].Value);

    private static bool IsMusic(SourceEntry entry, MigrationScript script, IReadOnlyList<string> names) =>
        script.Literals.Any(l => Segments(l) is { Length: > 1 } s && Eq(s[0], entry.Name)) || Has(script.MusicLiterals, entry.Name)
        || script.PlaysMusic && Has(names, entry.Name);

    private static bool IsUserFile(string file, IReadOnlyList<string> fileNames, IReadOnlyList<string> roms, bool savesValues) =>
        Eq(file, "VPReg.stg") ? savesValues
        : !Eq(file, "VPReg.ini")
          && (Has(fileNames, file) || roms.Any(r => r.Length >= 5 && Path.GetFileNameWithoutExtension(file).Contains(r, StringComparison.OrdinalIgnoreCase)));

    private static string[] Segments(string literal) =>
        literal.Split(['\\', '/'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Where(s => s != ".").ToArray();

    private static bool Eq(string a, string b) => a.Equals(b, StringComparison.OrdinalIgnoreCase);
    private static bool Has(IEnumerable<string> list, string value) => list.Contains(value, StringComparer.OrdinalIgnoreCase);
}
