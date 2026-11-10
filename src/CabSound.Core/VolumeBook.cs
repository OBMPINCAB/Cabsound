namespace CabSound.Core;

public enum SsfGroup { Backglass, Rear, Front, Sub }

/// <summary>
/// Per-table volume and SSF levels, keyed like PinVol ("VP.Table Name").
/// New tables start from the "System" entry, as in the imported PinVol data.
/// </summary>
public sealed class VolumeBook
{
    private readonly List<TableLevel> _tables;
    private readonly int _ssfLimitDb;

    public VolumeBook(IEnumerable<TableLevel> tables, int ssfLimitDb)
    {
        _tables = tables.ToList();
        _ssfLimitDb = ssfLimitDb;
    }

    public TableLevel Get(string key) =>
        Find(key) ?? (Find("System") ?? new TableLevel("System", 100, 100, 0, 0, 0)) with { Name = key };

    public TableLevel ChangeVolume(string key, int delta)
    {
        var t = Get(key);
        return Save(t with { Volume = Math.Clamp(t.Volume + delta, 0, 100) });
    }

    public TableLevel ChangeSsf(string key, SsfGroup group, int deltaDb)
    {
        var t = Get(key);
        int Clamp(int v) => Math.Clamp(v + deltaDb, -_ssfLimitDb, _ssfLimitDb);

        return Save(group switch
        {
            SsfGroup.Backglass => t with { BackglassDb = Clamp(t.BackglassDb) },
            SsfGroup.Rear => t with { RearDb = Clamp(t.RearDb) },
            SsfGroup.Front => t with { FrontDb = Clamp(t.FrontDb) },
            _ => t with { SubDb = Clamp(t.SubDb) },
        });
    }

    public bool IsAtSsfLimit(string key)
    {
        var t = Get(key);
        return new[] { t.BackglassDb, t.RearDb, t.FrontDb, t.SubDb }.Any(v => Math.Abs(v) >= _ssfLimitDb);
    }

    public List<TableLevel> All() => _tables.ToList();

    private TableLevel? Find(string key) => _tables.FirstOrDefault(t => t.Name == key);

    private TableLevel Save(TableLevel t)
    {
        var i = _tables.FindIndex(x => x.Name == t.Name);
        if (i >= 0) _tables[i] = t; else _tables.Add(t);
        return t;
    }
}
