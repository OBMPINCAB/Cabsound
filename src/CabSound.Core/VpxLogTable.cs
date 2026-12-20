using System.Text.RegularExpressions;

namespace CabSound.Core;

/// <summary>
/// The table VPX 10.9 is playing, from its log. Its own menu starts tables inside one process, so the command
/// line names no table. Order in the log: load table, then either close the menu's player and "Startup done",
/// or (rev 7267) "Table switch converted to in-place" = table on screen.
/// </summary>
public sealed class VpxLogTable
{
    private static readonly Regex Load = new(@"\] LoadGameFromFilename (.+\.vpx)\s*$", RegexOptions.IgnoreCase);
    private string? _loading;

    /// <summary>The playing table's file name without .vpx; null in the menu or when VPX is closed.</summary>
    public string? Current { get; private set; }

    public void Read(string line)
    {
        if (Load.Match(line) is { Success: true } m)
            _loading = Path.GetFileNameWithoutExtension(m.Groups[1].Value.Replace('\\', '/').Split('/')[^1]);
        else if ((line.Contains("[Player::Player@") && line.Contains("Startup done"))
                 || line.Contains("Table switch converted to in-place")) // rev 7267: the menu's player stays
            (Current, _loading) = (_loading, null);
        else if (line.Contains("] Closing player..."))
            Current = null;
        else if (line.Contains("] Starting VPX") || line.Contains("] Closing VPX"))
            (Current, _loading) = (null, null);
    }
}
