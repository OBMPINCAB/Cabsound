namespace CabSound.Core;

/// <summary>Finds tables in both layouts: all in one folder (10.8), or each in a folder of its own (10.9).</summary>
public static class TableFiles
{
    public static IReadOnlyList<string> Find(string folder) =>
        !Directory.Exists(folder) ? []
        : Directory.EnumerateFiles(folder)
            .Concat(Directory.EnumerateDirectories(folder).Select(d => Path.Combine(d, Path.GetFileName(d) + ".vpx")).Where(File.Exists))
            .Where(f => f.EndsWith(".vpx", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".fpt", StringComparison.OrdinalIgnoreCase))
            .Order(StringComparer.OrdinalIgnoreCase).ToList();
}
