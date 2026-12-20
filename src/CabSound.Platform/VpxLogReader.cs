using System.Text;
using CabSound.Core;

namespace CabSound.Platform;

/// <summary>Follows VPX 10.9's log (read-only, only the new part each time) to know which table its own menu started.</summary>
public sealed class VpxLogReader(string path)
{
    private VpxLogTable _table = new();
    private long _position;
    private string _rest = "";

    /// <summary>The playing table, or null.</summary>
    public string? Current()
    {
        try
        {
            if (!File.Exists(path)) return null;
            ReadNew();
            return _table.Current;
        }
        catch (IOException) { return _table.Current; } // busy for a moment: as before
    }

    private void ReadNew()
    {
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        if (file.Length < _position) (_position, _rest, _table) = (0, "", new VpxLogTable()); // new log
        file.Position = _position;
        using var reader = new StreamReader(file, Encoding.UTF8);
        var lines = (_rest + reader.ReadToEnd()).Split('\n');
        _position = file.Position;
        _rest = lines[^1]; // not complete yet
        foreach (var line in lines[..^1]) _table.Read(line);
    }
}
