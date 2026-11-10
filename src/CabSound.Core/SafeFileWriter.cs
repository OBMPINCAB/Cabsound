using System.Text;

namespace CabSound.Core;

/// <summary>
/// File writes that never leave a half-written file: write a temp file next to the target, then
/// rename it over the target (Equalizer APO reloads config files while they change).
/// UTF-8 without BOM, like Equalizer APO's own files.
/// </summary>
public static class SafeFileWriter
{
    private static readonly Encoding NoBom = new UTF8Encoding(false);

    public static void Write(string path, string text)
    {
        var temp = path + ".tmp";
        File.WriteAllText(temp, text, NoBom);
        File.Move(temp, path, overwrite: true);
    }

    /// <summary>Copies the file to backupDir as "name.yyyyMMdd-HHmmss.bak" and returns the copy's path.</summary>
    public static string Backup(string path, string backupDir, DateTime now)
    {
        Directory.CreateDirectory(backupDir);
        var stem = Path.Combine(backupDir, $"{Path.GetFileName(path)}.{now:yyyyMMdd-HHmmss}");
        var copy = stem + ".bak";
        for (var n = 2; File.Exists(copy); n++) copy = $"{stem}-{n}.bak";
        File.Copy(path, copy);
        return copy;
    }
}
