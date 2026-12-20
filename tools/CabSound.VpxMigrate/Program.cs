using System.Diagnostics;
using CabSound.Core;
using Microsoft.Data.Sqlite;

// CabSound VpxMigrate: one folder per table for VPX 10.9 (docs\vpx-109-migration-plan.md).
//   plan [table ...]      what each table needs (report in docs). Changes nothing.
//   copy <table> ...      copies those tables into the 10.9 Tables folder. Never moves, never overwrites newer files.
//   verify <table> ...    compares the copies with the sources. Changes nothing.
//   media <table> ...     Popper media, playlists (as tags) and title for 10.9's own launcher. Popper is only read; an existing .info is kept.
//   pov <table> ...       Attack from Mars' cabinet view, adjusted to each table's size, in its 10.9 .ini (backup in App\backups first).
// A table = its file name without .vpx. Options: --vp, --pup, --to <folder>, --report <file>, --popmedia <folder>, --popdb <file>.
var options = new Dictionary<string, string>();
var rest = new List<string>();
for (var i = 0; i < args.Length; i++)
{
    if (args[i].StartsWith("--") && i + 1 < args.Length) options[args[i][2..]] = args[++i];
    else rest.Add(args[i]);
}
var vp = options.GetValueOrDefault("vp", @"C:\vPinball\VisualPinball");
var pup = options.GetValueOrDefault("pup", @"C:\vPinball\PinUPSystem\PUPVideos");
var to = options.GetValueOrDefault("to", @"C:\VPinball 10.9\Tables");
var popMedia = options.GetValueOrDefault("popmedia", @"C:\vPinball\PinUPSystem\POPMedia\Visual Pinball X");
var popDb = options.GetValueOrDefault("popdb", @"C:\vPinball\PinUPSystem\PUPDatabase.db");
var report = options.GetValueOrDefault("report", Path.Combine(Environment.CurrentDirectory, "docs", "vpx-109-migration-report.md"));

// Not migrated (owner approved 2026-12-01): test tables, and Ghostbusters (needs 32-bit VPinSPA).
string[] excluded = ["JP's VPX7 Rev3 Elasticity_Test", "Nudge Test and Calibration", "Screen Size Calibration", "Ghostbusters (Stern 2016) LW"];
// No PuP in 10.9 (owner 2026-12-01: frame drops, backglass instead).
string[] noPup = ["Avengers (Stern 2012)4k1.4.1"];
const int MaxPath = 259;
const string PovReference = "Attack from Mars (Bally 1995) LW 2.02"; // the owner's view for all tables (2026-12-01)

try
{
    return rest switch
    {
        ["plan", .. var tables] => Plan(tables),
        ["copy", .. var tables] when tables.Count > 0 => Copy(tables),
        ["verify", .. var tables] when tables.Count > 0 => Verify(tables),
        ["media", .. var tables] when tables.Count > 0 => Media(tables),
        ["pov", .. var tables] when tables.Count > 0 => Pov(tables),
        _ => Usage(),
    };
}
catch (Exception e)
{
    Console.WriteLine("FAILED: " + e.Message);
    return 1;
}

int Usage()
{
    Console.WriteLine("usage: plan [table ...] | copy <table> ... | verify <table> ... | media <table> ... | pov <table> ...   [--vp dir] [--pup dir] [--to dir] [--report file]");
    return 2;
}

string SourceFolder(MigrationKind kind) => kind switch
{
    MigrationKind.Rom => Path.Combine(vp, @"VPinMAME\roms"),
    MigrationKind.Alias => Path.Combine(vp, "VPinMAME"),
    MigrationKind.Nvram => Path.Combine(vp, @"VPinMAME\nvram"),
    MigrationKind.Cfg => Path.Combine(vp, @"VPinMAME\cfg"),
    MigrationKind.AltSound => Path.Combine(vp, @"VPinMAME\altsound"),
    MigrationKind.AltColor => Path.Combine(vp, @"VPinMAME\altcolor"),
    MigrationKind.Pup => pup,
    MigrationKind.Music => Path.Combine(vp, "Music"),
    MigrationKind.User => Path.Combine(vp, "User"),
    _ => Path.Combine(vp, "Tables"),
};

List<string> Files(string folder) => Directory.Exists(folder) ? Directory.GetFiles(folder).Select(Path.GetFileName).OfType<string>().ToList() : [];
List<string> Folders(string folder) => Directory.Exists(folder) ? Directory.GetDirectories(folder).Select(Path.GetFileName).OfType<string>().ToList() : [];
List<SourceEntry> Entries(string folder) =>
    [.. Files(folder).Select(f => new SourceEntry(f, false)), .. Folders(folder).Select(f => new SourceEntry(f, true))];

MigrationSource ReadSource()
{
    var alias = Path.Combine(SourceFolder(MigrationKind.Alias), "VPMAlias.txt");
    return new MigrationSource
    {
        TableFiles = Files(SourceFolder(MigrationKind.Table)),
        TableFolders = Folders(SourceFolder(MigrationKind.Dmd)),
        Roms = Entries(SourceFolder(MigrationKind.Rom)),
        Nvram = Files(SourceFolder(MigrationKind.Nvram)),
        Cfg = Files(SourceFolder(MigrationKind.Cfg)),
        AltSound = Folders(SourceFolder(MigrationKind.AltSound)),
        AltColor = Folders(SourceFolder(MigrationKind.AltColor)),
        PupPacks = Folders(pup),
        EmptyPupPacks = Folders(pup).Where(p => !Directory.EnumerateFiles(Path.Combine(pup, p), "*", SearchOption.AllDirectories).Any()).ToList(),
        Music = Entries(SourceFolder(MigrationKind.Music)),
        UserFiles = Files(SourceFolder(MigrationKind.User)),
        Aliases = File.Exists(alias) ? MigrationPlanner.ParseAliases(VpxFile.ReadText(alias)) : [],
    };
}

MigrationScript? ReadScript(string table)
{
    var path = Path.Combine(SourceFolder(MigrationKind.Table), table + ".vpx");
    if (VpxFile.SidecarPath(path) is { } sidecar) return MigrationScript.Read(VpxFile.ReadText(sidecar));
    try { return VpxFile.Read(path).EmbeddedScript is { } s ? MigrationScript.Read(s) : null; }
    catch (Exception e) { Console.WriteLine($"{table}: {e.Message}"); return null; }
}

List<(MigrationItem Item, string From, string To)> FilesOf(TableMigration table) =>
    table.Items.Where(i => i.Kind != MigrationKind.Pup || !noPup.Contains(table.Table, StringComparer.OrdinalIgnoreCase)).SelectMany(i => MigrationCopy.Expand(
            Path.Combine(SourceFolder(i.Kind), i.Source), Path.Combine(to, table.Table, i.Target), i.IsFolder)
        .Where(f => !MigrationCopy.CrashesPup(f.From))
        .Select(f => (i, f.From, f.To))).ToList();

List<TableMigration> Select(IReadOnlyList<string> names)
{
    var source = ReadSource();
    var all = source.TableFiles.Where(f => f.EndsWith(".vpx", StringComparison.OrdinalIgnoreCase)).Select(Path.GetFileNameWithoutExtension).OfType<string>().ToList();
    foreach (var n in names)
    {
        if (!all.Contains(n, StringComparer.OrdinalIgnoreCase)) throw new ArgumentException("no such table: " + n);
        if (excluded.Contains(n, StringComparer.OrdinalIgnoreCase)) throw new ArgumentException("not migrated: " + n);
    }
    var wanted = names.Count > 0 ? names : all.Where(t => !excluded.Contains(t, StringComparer.OrdinalIgnoreCase)).ToList();
    return wanted.Order(StringComparer.OrdinalIgnoreCase).Select(t => MigrationPlanner.Plan(t, ReadScript(t), source)).ToList();
}

int Plan(IReadOnlyList<string> names)
{
    var rows = new List<string>();
    var flagged = new List<string>();
    long total = 0;
    var tables = Select(names);
    foreach (var t in tables)
    {
        var files = FilesOf(t);
        var size = files.Sum(f => new FileInfo(f.From).Length);
        total += size;
        var flags = t.Flags.ToList();
        var tooLong = files.Count(f => f.To.Length > MaxPath);
        if (tooLong > 0) flags.Add($"{tooLong} paths too long (longest {files.Max(f => f.To.Length)})");
        string Of(MigrationKind kind) => string.Join(", ", t.Items.Where(i => i.Kind == kind).Select(i => i.Source));
        var backglass = t.Items.Any(i => i.Source.EndsWith(".directb2s", StringComparison.OrdinalIgnoreCase)) ? "yes" : "-";
        rows.Add($"| {t.Table} | {backglass} | {Of(MigrationKind.Rom)} | {Of(MigrationKind.Nvram)} | {Of(MigrationKind.AltSound)} | {Of(MigrationKind.AltColor)} | {Of(MigrationKind.Pup)} | {Of(MigrationKind.Dmd)} | {Of(MigrationKind.Music)} | {Of(MigrationKind.User)} | {size / 1048576.0:N0} |");
        if (flags.Count > 0) flagged.Add($"- **{t.Table}**: {string.Join("; ", flags)}");
    }
    var used = tables.SelectMany(t => t.Items).Where(i => i.Kind == MigrationKind.Table).Select(i => i.Source).ToHashSet(StringComparer.OrdinalIgnoreCase);
    var unmatched = MigrationPlanner.Unmatched(Files(SourceFolder(MigrationKind.Table))).Where(f => !used.Contains(f)).ToList();
    var summary = $"{tables.Count} tables, {total / 1073741824.0:N1} GB, {flagged.Count} flagged.";
    File.WriteAllLines(report,
    [
        $"# VPX 10.9 migration report ({DateTime.Now:yyyy-MM-dd HH:mm})", "", summary, "",
        "## Flagged", .. flagged, "",
        "## Files that match no table", .. unmatched.Select(f => "- " + f), "",
        "## Tables", "| Table | Backglass | ROM | NVRAM | AltSound | AltColor | PuP | DMD folder | Music | User | MB |",
        "|---|---|---|---|---|---|---|---|---|---|---|", .. rows,
    ]);
    Console.WriteLine(summary);
    Console.WriteLine("Report: " + report);
    return 0;
}

int Copy(IReadOnlyList<string> names)
{
    if (Process.GetProcesses().FirstOrDefault(p => p.ProcessName.StartsWith("VPinball", StringComparison.OrdinalIgnoreCase)
            || p.ProcessName.StartsWith("PinUp", StringComparison.OrdinalIgnoreCase)) is { } running)
        throw new InvalidOperationException($"close {running.ProcessName} first");
    foreach (var t in Select(names))
    {
        var files = FilesOf(t);
        if (files.FirstOrDefault(f => f.To.Length > MaxPath) is { To: not null } bad) throw new InvalidOperationException("path too long: " + bad.To);
        var outcomes = files.Select(f => (f.To, Outcome: MigrationCopy.CopyFile(f.From, f.To, to))).ToList();
        Console.WriteLine($"{t.Table}: " + string.Join(", ", outcomes.GroupBy(o => o.Outcome).Select(g => $"{g.Count()} {g.Key}")));
        foreach (var o in outcomes.Where(o => o.Outcome == CopyOutcome.KeptNewer)) Console.WriteLine("  kept newer: " + o.To);
    }
    return 0;
}

int Media(IReadOnlyList<string> names)
{
    var playlists = ReadPlaylists();
    foreach (var t in names)
    {
        var folder = Path.Combine(to, t);
        if (!File.Exists(Path.Combine(folder, t + ".vpx"))) throw new ArgumentException("not copied yet: " + t);
        var media = Directory.EnumerateDirectories(popMedia)
            .SelectMany(d => Directory.EnumerateFiles(d).Select(f => (From: f, Target: FrontendImport.MediaTarget(Path.GetFileName(d), Path.GetFileName(f), t))))
            .Where(m => m.Target is not null).Select(m => (m.From, To: Path.Combine(folder, m.Target!))).ToList();
        if (media.FirstOrDefault(m => m.To.Length > MaxPath) is { To: not null } bad) throw new InvalidOperationException("path too long: " + bad.To);
        var outcomes = media.Select(m => MigrationCopy.CopyFile(m.From, m.To, to)).ToList();
        var different = media.Count(m => !MigrationCopy.Same(m.From, m.To));

        var info = Path.Combine(folder, t + ".info");
        var tags = FrontendImport.Tags(playlists.GetValueOrDefault(t, []));
        var kept = File.Exists(info);
        if (!kept) File.WriteAllText(info, FrontendImport.InfoJson(t, tags));
        Console.WriteLine($"{t}: {media.Count} media ({string.Join(", ", outcomes.GroupBy(o => o).Select(g => $"{g.Count()} {g.Key}"))}, {different} different), .info {(kept ? "kept" : "written")}, tags: {string.Join(", ", tags)}");
    }
    return 0;
}

// Game name in Popper -> its playlists.
Dictionary<string, List<string>> ReadPlaylists()
{
    SQLitePCL.raw.SetProvider(new SQLitePCL.SQLite3Provider_winsqlite3());
    var result = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
    using var db = new SqliteConnection($"Data Source={popDb};Mode=ReadOnly");
    db.Open();
    using var cmd = db.CreateCommand();
    cmd.CommandText = "SELECT g.GameName, p.PlayName FROM PlayListDetails d JOIN Games g ON g.GameID = d.GameID JOIN PlayLists p ON p.PlayListID = d.PlayListID WHERE d.Visible = 1 ORDER BY p.PlayName";
    using var r = cmd.ExecuteReader();
    while (r.Read())
    {
        if (!result.TryGetValue(r.GetString(0), out var list)) result[r.GetString(0)] = list = [];
        if (!list.Contains(r.GetString(1))) list.Add(r.GetString(1));
    }
    return result;
}

int Pov(IReadOnlyList<string> names)
{
    if (Process.GetProcesses().Any(p => p.ProcessName.StartsWith("VPinball", StringComparison.OrdinalIgnoreCase))) throw new InvalidOperationException("close VPX first");
    string Ini(string table) => Path.Combine(to, table, table + ".ini");
    PlayfieldSize Size(string table) => VpxFile.ReadSize(Path.Combine(to, table, table + ".vpx")) ?? throw new InvalidOperationException("no playfield size: " + table);
    var reference = File.ReadAllText(Ini(PovReference));
    var referenceSize = Size(PovReference);
    var backups = Path.Combine(@"C:\vPinball\CabSound\App\backups", $"ini-before-pov-{DateTime.Now:yyyyMMdd-HHmmss}");
    foreach (var t in names.Where(t => !t.Equals(PovReference, StringComparison.OrdinalIgnoreCase)))
    {
        var size = Size(t);
        var old = File.Exists(Ini(t)) ? VpxFile.ReadText(Ini(t)) : "";
        var text = TablePov.Apply(reference, referenceSize, old, size);
        if (old != "")
        {
            Directory.CreateDirectory(backups);
            File.Copy(Ini(t), Path.Combine(backups, t + ".ini"));
        }
        File.WriteAllText(Ini(t), text, System.Text.Encoding.Latin1);
        Console.WriteLine($"{t}: {size.Width:0} x {size.Height:0}, scale x {referenceSize.Width / size.Width:0.000}, y {referenceSize.Height / size.Height:0.000}{(old == "" ? ", new .ini" : "")}");
    }
    if (Directory.Exists(backups)) Console.WriteLine("backup: " + backups);
    return 0;
}

int Verify(IReadOnlyList<string> names)
{
    var bad = 0;
    foreach (var t in Select(names))
    {
        var files = FilesOf(t);
        var different = files.Where(f => !MigrationCopy.Same(f.From, f.To)).ToList();
        bad += different.Count;
        Console.WriteLine($"{t.Table}: {files.Count} files, {different.Count} different");
        foreach (var f in different) Console.WriteLine("  " + f.To);
    }
    return bad == 0 ? 0 : 1;
}
