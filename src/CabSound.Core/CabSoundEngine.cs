namespace CabSound.Core;

/// <summary>What the engine needs from the outside world (Windows volume, files, pop-up).</summary>
public interface IEngineOutput
{
    void SetVolume(int percent);
    void WriteInclude(string text);
    void SaveData(CabSoundData data);
    void ShowPopup(PopupInfo info);
}

/// <summary>
/// What the quick pop-up shows. Value: "43" for volume, "+3 dB" for an SSF offset.
/// Level: 0..1 for the level bar (volume 0..100, SSF -limit..+limit).
/// </summary>
public sealed record PopupInfo(string Table, string Group, string Value, bool AtLimit, double Level);

/// <summary>
/// CabSound's brain: applies a table's levels when it starts, and button actions (Layout 1)
/// while it runs. Volume is applied at once; SSF changes and saving go through WriteScheduler.
/// Call from one thread only.
/// </summary>
public sealed class CabSoundEngine(CabSoundData data, IEngineOutput output)
{
    private readonly VolumeBook _book = new(data.Tables, data.SsfLimitDb);
    private readonly WriteScheduler _writes = new();

    public string CurrentTable { get; private set; } = PinVolImport.SystemRow;

    /// <summary>Levels of the running table (System volume + 0 offsets if it's new).</summary>
    public TableLevel Current => _book.Get(CurrentTable);

    public void TableChanged(string key, long nowMs)
    {
        CurrentTable = key;
        output.SetVolume(_book.Get(key).Volume);
        output.WriteInclude(Include());
    }

    public void Handle(CabAction action, long nowMs)
    {
        switch (action)
        {
            case CabAction.TableUp: ChangeVolume(+1, nowMs); break;
            case CabAction.TableDown: ChangeVolume(-1, nowMs); break;
            case CabAction.BackglassUp: ChangeSsf(SsfGroup.Backglass, +1, nowMs); break;
            case CabAction.BackglassDown: ChangeSsf(SsfGroup.Backglass, -1, nowMs); break;
            // Front exciters (near the player) are RL RR: VPX 6-channel mode puts its rear channels
            // at the lockbar (measured on the cabinet). PinVol's 'Front Sides' (SL SR) is the backbox end.
            case CabAction.FrontUp: ChangeSsf(SsfGroup.Rear, +1, nowMs); break;
            case CabAction.FrontDown: ChangeSsf(SsfGroup.Rear, -1, nowMs); break;
        }
    }

    public void Tick(long nowMs) => Write(_writes.Due(nowMs));

    /// <summary>On exit: always write both files, so a write that failed earlier is repaired too.</summary>
    public void Flush()
    {
        _writes.TakeAll();
        Write((true, true));
    }

    public CabSoundData Snapshot() => data with { Tables = _book.All() };

    /// <summary>Table volume change per press, 1..10 (saved).</summary>
    public void SetVolumeStep(int step, long nowMs)
    {
        data = data with { VolumeStep = Math.Clamp(step, 1, 10) };
        _writes.DataChanged(nowMs);
    }

    private void ChangeVolume(int direction, long nowMs)
    {
        var t = _book.ChangeVolume(CurrentTable, direction * data.VolumeStep);
        output.SetVolume(t.Volume);
        output.ShowPopup(new PopupInfo(CurrentTable, "Table volume", $"{t.Volume}", false, t.Volume / 100.0));
        _writes.DataChanged(nowMs);
    }

    private void ChangeSsf(SsfGroup group, int delta, long nowMs)
    {
        var t = _book.ChangeSsf(CurrentTable, group, delta);
        var (name, value) = group switch
        {
            SsfGroup.Backglass => ("Backbox", t.BackglassDb),
            SsfGroup.Rear => ("Front exciters", t.RearDb),
            _ => ("Rear exciters", t.FrontDb),
        };
        var limit = data.SsfLimitDb;
        var level = Math.Clamp((value + limit) / (2.0 * limit), 0, 1);
        output.ShowPopup(new PopupInfo(CurrentTable, name, $"{value:+0;-0;0} dB", Math.Abs(value) >= limit, level));
        _writes.IncludeChanged(nowMs);
        _writes.DataChanged(nowMs);
    }

    private void Write((bool Include, bool Data) due)
    {
        if (due.Include) output.WriteInclude(Include());
        if (due.Data) output.SaveData(Snapshot());
    }

    private string Include() =>
        CabSoundIncludeFile.Build(_book.Get(CurrentTable), data.Calibration, data.SubConnected);
}
