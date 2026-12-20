using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace CabSound.Core;

public enum CopyOutcome { Copied, Same, KeptNewer }

/// <summary>Copies files into the 10.9 folder: never outside it, never over a newer file, sources untouched.</summary>
public static class MigrationCopy
{
    public static CopyOutcome CopyFile(string from, string to, string root)
    {
        var fullRoot = Path.GetFullPath(root).TrimEnd('\\') + "\\";
        var target = Path.GetFullPath(to);
        if (!target.StartsWith(fullRoot, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"Refused, outside {root}: {target}");

        if (File.Exists(target))
        {
            if (Same(from, target)) return CopyOutcome.Same;
            if (File.GetLastWriteTimeUtc(target) > File.GetLastWriteTimeUtc(from)) return CopyOutcome.KeptNewer;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        var temp = target + ".copying";
        File.Copy(from, temp, overwrite: true);
        File.Move(temp, target, overwrite: true);
        return CopyOutcome.Copied;
    }

    /// <summary>The files of one item: itself, or everything in the folder.</summary>
    public static IEnumerable<(string From, string To)> Expand(string from, string to, bool isFolder) =>
        isFolder
            ? Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories).Select(f => (f, Path.Combine(to, Path.GetRelativePath(from, f))))
            : [(from, to)];

    /// <summary>A PupCapture image the 10.9 PuP plugin crashes on: it reads the number before ".bmp" as an int.</summary>
    public static bool CrashesPup(string path) =>
        Path.GetFileName(Path.GetDirectoryName(path) ?? "").Equals("PupCapture", StringComparison.OrdinalIgnoreCase)
        && CaptureNumber.Match(Path.GetFileName(path)) is { Success: true } m
        && !int.TryParse(m.Groups[1].Value, out _);

    private static readonly Regex CaptureNumber = new(@"(\d+)\.bmp", RegexOptions.IgnoreCase);

    public static bool Same(string a, string b)
    {
        if (!File.Exists(a) || !File.Exists(b) || new FileInfo(a).Length != new FileInfo(b).Length) return false;
        using var sa = File.OpenRead(a);
        using var sb = File.OpenRead(b);
        return SHA256.HashData(sa).AsSpan().SequenceEqual(SHA256.HashData(sb));
    }
}
