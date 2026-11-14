using System.Diagnostics;
using CabSound.Core;

// CabSound TableCheck: sound/SSF checks for VPX tables.
//   scan [folder ...]      every table in the folders (default: VPX + Future Pinball tables): full list + details file. Changes nothing.
//   check <table.vpx>      one table's details. Changes nothing.
//   mono <table.vpx>       stereo table sounds -> mono. Backup first; patched copy verified (streams + VPX loads it) before it replaces the table.
//   backglass <table.vpx> <name|prefix*> ...   those Table-output sounds -> Backglass output (callouts/effects to the backbox). Same safety steps.
// Options: --backups <dir> (default App\backups), --vpx <VPinballX64.exe>.
const string DefaultTables = @"C:\vPinball\VisualPinball\Tables";
const string DefaultFpTables = @"C:\vPinball\FuturePinball\Tables";
const string DefaultBackups = @"C:\vPinball\CabSound\App\backups";
const string DefaultVpx = @"C:\vPinball\VisualPinball\VPinballX64.exe";

var options = new Dictionary<string, string>();
var rest = new List<string>();
for (var i = 0; i < args.Length; i++)
{
    if (args[i].StartsWith("--") && i + 1 < args.Length) options[args[i][2..]] = args[++i];
    else rest.Add(args[i]);
}
var backups = options.GetValueOrDefault("backups", DefaultBackups);
var vpx = options.GetValueOrDefault("vpx", DefaultVpx);

try
{
    return rest switch
    {
        ["scan", .. var folders] => Scan(folders.Count > 0 ? folders : [DefaultTables, DefaultFpTables]),
        ["check", var table] => Check(table),
        ["mono", var table] => Mono(table),
        ["backglass", var table, .. var patterns] when patterns.Count > 0 => Backglass(table, patterns),
        ["restore", var table, var backupVpx, .. var patterns] when patterns.Count > 0 => Restore(table, backupVpx, patterns),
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
    Console.WriteLine("usage: scan [folder ...] | check <table.vpx> | mono <table.vpx> | backglass <table.vpx> <name|prefix*> ... | restore <table.vpx> <backup.vpx> <name|prefix*> ...   [--backups dir] [--vpx exe]");
    return 2;
}

TableScan ScanOne(string path)
{
    var file = Path.GetFileName(path);
    var backupNames = Directory.Exists(backups) ? Directory.GetFiles(backups).Select(Path.GetFileName).OfType<string>().ToList() : [];
    var sidecar = VpxFile.SidecarPath(path);
    var sidecarText = sidecar is null ? null : VpxFile.ReadText(sidecar);
    var changed = TableSoundReport.ChangedBefore(file, backupNames, sidecarText);
    if (!path.EndsWith(".vpx", StringComparison.OrdinalIgnoreCase)) return TableScan.NotScanned(file, "Future Pinball table (not handled)", changed);
    try
    {
        var vpxFile = VpxFile.Read(path);
        var script = sidecarText ?? vpxFile.EmbeddedScript;
        if (script is null) return TableScan.NotScanned(file, "script not readable (protected table?)", changed);
        var findings = TableSoundCheck.Run(script, vpxFile.Sounds.Select(s => s.Sound.Info).ToList());
        return TableScan.Scanned(file, findings, vpxFile.Sounds.Count, TableSoundReport.Rom(script), sidecar is not null, changed);
    }
    catch (Exception e)
    {
        return TableScan.NotScanned(file, "could not read: " + e.Message, changed);
    }
}

int Scan(IReadOnlyList<string> folders)
{
    var files = folders.Where(Directory.Exists)
        .SelectMany(f => Directory.EnumerateFiles(f).Where(p => p.EndsWith(".vpx", StringComparison.OrdinalIgnoreCase) || p.EndsWith(".fpt", StringComparison.OrdinalIgnoreCase)))
        .Order(StringComparer.OrdinalIgnoreCase).ToList();
    foreach (var f in folders.Where(f => !Directory.Exists(f))) Console.WriteLine($"(folder not found: {f})");
    var results = new List<TableScan>();
    foreach (var (f, n) in files.Select((f, n) => (f, n + 1)))
    {
        Console.Error.Write($"\r{n}/{files.Count} {Path.GetFileName(f),-70}");
        results.Add(ScanOne(f));
    }
    Console.Error.WriteLine();
    var summary = TableSoundReport.Summary(results);
    var report = Path.Combine(Environment.CurrentDirectory, $"table-check-{DateTime.Now:yyyyMMdd-HHmmss}.txt");
    File.WriteAllText(report, summary + Environment.NewLine + Environment.NewLine +
        string.Join(Environment.NewLine + Environment.NewLine, results.OrderBy(r => r.File, StringComparer.OrdinalIgnoreCase).Select(TableSoundReport.Detail)));
    Console.WriteLine(summary);
    Console.WriteLine();
    Console.WriteLine("Full report: " + report);
    return 0;
}

int Check(string table)
{
    Console.WriteLine(TableSoundReport.Detail(ScanOne(Path.GetFullPath(table))));
    return 0;
}

int Mono(string table)
{
    table = Path.GetFullPath(table);
    var contents = ReadClosed(table);
    var replace = new Dictionary<string, VpxSound>();
    foreach (var (stream, sound) in contents.Sounds.Where(s => s.Sound.CanMakeMono))
    {
        var (mono, peakIn, peakOut) = sound.MakeMono();
        replace[stream] = mono;
        Console.WriteLine($"{sound.Name}: stereo -> mono, peak {peakIn} -> {peakOut}");
    }
    foreach (var (_, s) in contents.Sounds.Where(s => s.Sound.Output == SoundOutput.Table && s.Sound.Channels == 2 && !s.Sound.CanMakeMono))
        Console.WriteLine($"{s.Name}: skipped ({s.Bits}-bit)");
    if (replace.Count == 0) { Console.WriteLine("No stereo 16-bit table sounds: nothing to do."); return 0; }
    return Patch(table, contents, replace, "now mono");
}

// Callouts and game effects set to Table output play on the exciters; Backglass output plays them on the backbox.
int Backglass(string table, IReadOnlyList<string> patterns)
{
    table = Path.GetFullPath(table);
    var contents = ReadClosed(table);
    var replace = new Dictionary<string, VpxSound>();
    foreach (var (stream, sound) in contents.Sounds.Where(s => s.Sound.Output == SoundOutput.Table && VpxSound.NameMatches(s.Sound.Name, patterns)))
    {
        replace[stream] = sound.WithOutput(SoundOutput.Backglass);
        Console.WriteLine($"{sound.Name}: Table -> Backglass");
    }
    foreach (var p in patterns.Where(p => !contents.Sounds.Any(s => VpxSound.NameMatches(s.Sound.Name, [p]))))
        Console.WriteLine($"(no sound matches {p})");
    if (replace.Count == 0) { Console.WriteLine("No Table-output sound matches: nothing to do."); return 0; }
    return Patch(table, contents, replace, "now on the backbox");
}

// Undo a mono step for some sounds: their audio comes back from a backup .vpx; output (e.g. backbox) stays as it is now.
int Restore(string table, string backupVpx, IReadOnlyList<string> patterns)
{
    table = Path.GetFullPath(table);
    var contents = ReadClosed(table);
    var old = VpxFile.Read(Path.GetFullPath(backupVpx)).Sounds.ToDictionary(s => s.Stream, s => s.Sound);
    var replace = new Dictionary<string, VpxSound>();
    foreach (var (stream, sound) in contents.Sounds.Where(s => VpxSound.NameMatches(s.Sound.Name, patterns)))
    {
        if (!old.TryGetValue(stream, out var before) || !before.Name.Equals(sound.Name, StringComparison.OrdinalIgnoreCase))
        { Console.WriteLine($"{sound.Name}: not in the backup at {stream}, skipped"); continue; }
        if (before.Channels == sound.Channels && before.Data.SequenceEqual(sound.Data)) continue;
        replace[stream] = sound.WithAudioFrom(before);
        Console.WriteLine($"{sound.Name}: {sound.Channels} ch -> {before.Channels} ch from backup ({sound.Output} output kept)");
    }
    if (replace.Count == 0) { Console.WriteLine("Nothing differs from the backup: nothing to do."); return 0; }
    return Patch(table, contents, replace, "restored from the backup");
}

VpxFile.Contents ReadClosed(string table)
{
    var running = Process.GetProcesses().Select(p => p.ProcessName)
        .Where(n => n.StartsWith("VPinballX", StringComparison.OrdinalIgnoreCase) || n.StartsWith("PinUp", StringComparison.OrdinalIgnoreCase)).Distinct().ToList();
    if (running.Count > 0) throw new InvalidOperationException("close these first: " + string.Join(", ", running));
    return VpxFile.Read(table);
}

// Patched copy in %TEMP%; only the given sound streams may change; VPX must open it; then backup + replace.
int Patch(string table, VpxFile.Contents contents, Dictionary<string, VpxSound> replace, string what)
{
    var work = Path.Combine(Path.GetTempPath(), "CabSound.TableCheck", Path.GetFileNameWithoutExtension(table));
    if (Directory.Exists(work)) Directory.Delete(work, true);
    Directory.CreateDirectory(work);
    var patched = Path.Combine(work, Path.GetFileName(table));
    try
    {
        VpxFile.WriteWithSounds(table, patched, replace);

        var problems = VpxPatchCheck.Problems(VpxFile.StreamHashes(table), VpxFile.StreamHashes(patched), replace.Keys.ToList());
        if (problems.Count > 0) throw new InvalidOperationException("patched copy differs unexpectedly: " + string.Join("; ", problems));
        Console.WriteLine($"Streams: only the {replace.Count} sound streams changed.");

        VerifyWithVpx(patched, contents.EmbeddedScript);
        Console.WriteLine("VPX opens the patched copy (no hash error, script unchanged).");

        var backup = SafeFileWriter.Backup(table, backups, DateTime.Now);
        if (VpxFile.FileHash(backup) != VpxFile.FileHash(table)) throw new IOException("backup copy does not match the table");
        Console.WriteLine("Backup: " + backup);

        var hash = VpxFile.FileHash(patched);
        File.Copy(patched, table, overwrite: true);
        if (VpxFile.FileHash(table) != hash) throw new IOException($"table copy does not match the patched copy; restore from {backup}");
        Console.WriteLine($"Done: {replace.Count} sounds {what} in {Path.GetFileName(table)}.");
        return 0;
    }
    finally { Directory.Delete(work, true); }
}

// VPX -ExtractVBS writes <table>.vbs and vpinball.log into the working folder: run it on the copy, in the work folder only.
void VerifyWithVpx(string patched, string? expectedScript)
{
    var dir = Path.GetDirectoryName(patched)!;
    using var p = Process.Start(new ProcessStartInfo(vpx, ["-ExtractVBS", patched]) { WorkingDirectory = dir, UseShellExecute = false })
        ?? throw new InvalidOperationException("could not start VPX");
    if (!p.WaitForExit(TimeSpan.FromMinutes(3))) { p.Kill(); throw new TimeoutException("VPX -ExtractVBS did not finish"); }
    var log = Path.Combine(dir, "vpinball.log");
    if (File.Exists(log) && File.ReadAllText(log).Contains("hash", StringComparison.OrdinalIgnoreCase))
        throw new InvalidOperationException("VPX reports a table hash problem; see " + log);
    var vbs = Path.ChangeExtension(patched, ".vbs");
    if (!File.Exists(vbs)) throw new InvalidOperationException("VPX did not extract the script from the patched copy");
    if (expectedScript is not null && VpxFile.ReadText(vbs) != expectedScript) throw new InvalidOperationException("extracted script differs from the original");
}
