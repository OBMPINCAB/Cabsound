namespace CabSound.Core;

public enum SsfGroup { Backglass, Rear, Front, Sub }

/// <summary>
/// Per-table volume and SSF offsets (on top of the cabinet calibration), keyed like PinVol
/// ("VP.Table Name"). New tables get the "System" entry's volume and 0 dB offsets.
/// Offsets imported beyond the limit are kept; buttons can only move them back toward it.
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

    public TableLevel Get(string key)
    {
        if (Find(key) is { } t) return t;
        var system = Find(PinVolImport.SystemRow);
        return new TableLevel(key, system?.Volume ?? 100, system?.Volume2 ?? 100, 0, 0, 0);
    }

    public TableLevel ChangeVolume(string key, int delta)
    {
        var t = Get(key);
        return Save(t with { Volume = Math.Clamp(t.Volume + delta, 0, 100) });
    }

    public TableLevel ChangeSsf(string key, SsfGroup group, int deltaDb)
    {
        var t = Get(key);
        int Clamp(int v)
        {
            var next = v + deltaDb;
            if (Math.Abs(next) <= _ssfLimitDb) return next;
            // Beyond the limit: allow moves back toward it, otherwise stop at the limit (or stay put)
            return Math.Abs(next) < Math.Abs(v) ? next : Math.Abs(v) > _ssfLimitDb ? v : Math.Sign(next) * _ssfLimitDb;
        }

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
