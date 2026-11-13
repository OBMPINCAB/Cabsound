namespace CabSound.Core;

/// <summary>What the engine needs from the outside world (Windows volume, files, pop-up).</summary>
public interface IEngineOutput
{
    void SetVolume(int percent);
    void WriteInclude(string text);
    void SaveData(CabSoundData data);
    void ShowPopup(PopupInfo info);

    /// <summary>From now on SetVolume goes to this sound card (the owner picked another one on the Sound tab).</summary>
    void UseSoundCard(string id, string name) { }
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
    private readonly VolumeBook _book = new(data.Tables, data.SsfLimitDb, data.SsfBoostLimitDb);
    private readonly WriteScheduler _writes = new();

    /// <summary>The six presets (never null in here; old data gets them from the cabinet's old low cuts).</summary>
    private List<Preset> _presets = Presets.Normalize(data.Presets,
        LowCutChoices.Cabinet(data.SoundOrDefault, LowCutGroup.Backbox), LowCutChoices.Cabinet(data.SoundOrDefault, LowCutGroup.Exciters));

    public string CurrentTable { get; private set; } = PinVolImport.SystemRow;

    /// <summary>Levels of the running table (System volume + 0 offsets if it's new).</summary>
    public TableLevel Current => _book.Get(CurrentTable);

    /// <summary>Night mode (PinVol style): the Night level replaces the Global level until toggled off.</summary>
    public bool NightMode { get; private set; }

    public void TableChanged(string key, long nowMs)
    {
        CurrentTable = key;
        if (TableRunning) Calibrating = false; // a table starts: it gets its normal levels
        ApplyVolume();
        output.WriteInclude(Include());
    }

    // --- Calibration mode: while a calibration window is open ---

    public const string PopperRow = "PinUP Popper";

    /// <summary>
    /// A calibration window is open: CabSound.txt holds the trial levels only (no preset, no table), Windows
    /// volume belongs to the window's slider, and level keys, volume keys and the menu do nothing.
    /// </summary>
    public bool Calibrating { get; private set; }

    /// <summary>A table is running (anything other than System or PinUP Popper).</summary>
    public bool TableRunning => CurrentTable is not (PinVolImport.SystemRow or PopperRow);

    private GroupLevels _trial;
    private int? _trialExciterCut;

    /// <summary>Starts calibration mode: flat trial, volume 10 %. false (and nothing changes) while a table runs.</summary>
    public bool BeginCalibration()
    {
        if (TableRunning) return false;
        if (Calibrating) return true;
        Calibrating = true;
        (_trial, _trialExciterCut) = (new GroupLevels(0, 0, 0, 0), null);
        output.SetVolume(10);
        output.WriteInclude(Include());
        return true;
    }

    /// <summary>The levels to try (written lowered by the boost limit, as a table's are) and the exciter low cut; written at once.</summary>
    public void SetCalibrationTrial(GroupLevels trial, int? exciterCut)
    {
        if (!Calibrating) return;
        (_trial, _trialExciterCut) = (trial, exciterCut);
        output.WriteInclude(Include());
    }

    /// <summary>The calibration window's volume slider, 0..100, applied at once.</summary>
    public void SetCalibrationVolume(int percent)
    {
        if (Calibrating) output.SetVolume(Math.Clamp(percent, 0, 100));
    }

    /// <summary>
    /// Leaves calibration mode: the normal file and the table's volume are written again. apply = the new
    /// calibration to keep (Sub stays as it is), with an undo point; null = nothing is saved.
    /// </summary>
    public void EndCalibration(GroupLevels? apply, DateOnly today, long nowMs)
    {
        if (!Calibrating) return;
        Calibrating = false;
        if (apply is { } a)
        {
            SaveSettingsUndoPoint();
            var next = ClampCalibration(a with { Sub = data.Calibration.Sub });
            data = data with { Calibration = next, CalibratedOn = today.ToString("yyyy-MM-dd"), CalibratedValues = next };
            _writes.DataChanged(nowMs);
        }
        ApplyVolume();
        output.WriteInclude(Include());
    }

    /// <summary>The limit check's result (see LowCutChoices.IsRisky); only the rattle warning uses it.</summary>
    public void SaveExciterLimit(int? cut, DateOnly today, long nowMs)
    {
        data = data with { ExciterLimit = new ExciterLimit(cut, today.ToString("yyyy-MM-dd")) };
        _writes.DataChanged(nowMs);
    }

    /// <summary>A finished speaker check: its one-line verdict, shown on the Sound tab.</summary>
    public void SaveSpeakerCheck(string summary, DateOnly today, long nowMs)
    {
        data = data with { SpeakerCheck = new SpeakerCheckResult(summary, today.ToString("yyyy-MM-dd")) };
        _writes.DataChanged(nowMs);
    }

    /// <summary>Where a cabinet window was left when it closed, and its rotation.</summary>
    public void SaveToolWindowPlace(ToolWindowPlace place, long nowMs)
    {
        if (data.ToolWindow == place) return;
        data = data with { ToolWindow = place };
        _writes.DataChanged(nowMs);
    }

    public void Handle(CabAction action, long nowMs)
    {
        if (Calibrating) return;
        switch (action)
        {
            case CabAction.TableUp: ChangeVolume(+1, nowMs, true); break;
            case CabAction.TableDown: ChangeVolume(-1, nowMs, true); break;
            case CabAction.BackglassUp: ChangeSsf(SsfGroup.Backglass, +1, nowMs, true); break;
            case CabAction.BackglassDown: ChangeSsf(SsfGroup.Backglass, -1, nowMs, true); break;
            // Front exciters (near the player) are RL RR, as VPX sends them (see EqApoFile)
            case CabAction.FrontUp: ChangeSsf(SsfGroup.Front, +1, nowMs, true); break;
            case CabAction.FrontDown: ChangeSsf(SsfGroup.Front, -1, nowMs, true); break;
            case CabAction.RearUp: ChangeSsf(SsfGroup.Rear, +1, nowMs, true); break;
            case CabAction.RearDown: ChangeSsf(SsfGroup.Rear, -1, nowMs, true); break;
            case CabAction.GlobalUp: ChangeGlobal(+1, nowMs, true); break;
            case CabAction.GlobalDown: ChangeGlobal(-1, nowMs, true); break;
            case CabAction.NightMode: ToggleNightMode(); break;
        }
    }

    /// <summary>One on-screen menu change: same as the buttons, but no pop-up (the menu shows the value itself).</summary>
    public void ApplyMenu(MenuEffect e, IReadOnlyList<MonitorInfo> monitors, long nowMs)
    {
        if (Calibrating) return;
        switch (e.Row)
        {
            case MenuRow.TableVolume: ChangeVolume(e.Direction, nowMs, false); break;
            case MenuRow.Preset: StepPreset(e.Direction, nowMs); break;
            case MenuRow.Backbox: ChangeSsf(SsfGroup.Backglass, e.Direction, nowMs, false); break;
            case MenuRow.FrontExciters: ChangeSsf(SsfGroup.Front, e.Direction, nowMs, false); break;
            case MenuRow.RearExciters: ChangeSsf(SsfGroup.Rear, e.Direction, nowMs, false); break;
            case MenuRow.BackboxLowCut: StepLowCut(LowCutGroup.Backbox, e.Direction, nowMs); break;
            case MenuRow.ExciterLowCut: StepLowCut(LowCutGroup.Exciters, e.Direction, nowMs); break;
            case MenuRow.GlobalVolume: ChangeGlobal(e.Direction, nowMs, false); break;
            case MenuRow.NightMode: SetNightMode(e.Direction > 0); break;
            case MenuRow.Reset: Reset(CurrentTable, nowMs); break;
            case MenuRow.BackToPreset: SaveUndoPoint([CurrentTable]); BackToPreset(CurrentTable, nowMs); break;
            case MenuRow.SaveToPreset: SaveToPreset(CurrentTable, nowMs); break;
            case MenuRow.AllOnPreset: PutAllOnPreset(Current.Preset, nowMs); break;
            default:
                var overlays = data.Overlays ?? OverlayLayout.Defaults([]);
                SetOverlay(e.Window, OverlayEditor.Step(overlays.Get(e.Window), e.Row, e.Direction, monitors), nowMs);
                break;
        }
    }

    // --- Window edits (step E): no pop-up; nothing happens when nothing changed ---

    /// <summary>Sets any table's levels (the table is levels.Name).</summary>
    public void SetLevels(TableLevel levels, long nowMs) => Store([levels], nowMs);

    /// <summary>System volume, own adjustments 0, the preset's low cuts; Volume2 and the preset kept.</summary>
    public void Reset(string table, long nowMs)
    {
        var volume = _book.Get(PinVolImport.SystemRow).Volume;
        Store([_book.Get(table) with
        {
            Volume = volume, BackglassDb = 0, RearDb = 0, FrontDb = 0, SubDb = 0, BackboxLowCut = null, ExciterLowCut = null,
        }], nowMs);
    }

    /// <summary>Copies volume, preset, SSF offsets and low cuts; each target keeps its name and Volume2.</summary>
    public void CopyLevels(string from, IEnumerable<string> to, long nowMs)
    {
        var s = _book.Get(from);
        Store(to.Where(name => name != from).Select(name => _book.Get(name) with
        {
            Volume = s.Volume, BackglassDb = s.BackglassDb, RearDb = s.RearDb, FrontDb = s.FrontDb, SubDb = s.SubDb,
            BackboxLowCut = s.BackboxLowCut, ExciterLowCut = s.ExciterLowCut, Preset = s.Preset,
        }).ToList(), nowMs);
    }

    // --- Presets ---

    /// <summary>Puts one table on a preset (0..5); nothing happens when it is already on it.</summary>
    public void SetPreset(string table, int index, long nowMs) =>
        SetLevels(_book.Get(table) with { Preset = Presets.Index(index) }, nowMs);

    /// <summary>The running table's next (+1) or previous (-1) preset, going round the six.</summary>
    public void StepPreset(int direction, long nowMs) =>
        SetPreset(CurrentTable, (Presets.Index(Current.Preset) + direction + Presets.Count) % Presets.Count, nowMs);

    /// <summary>
    /// Puts many tables on a preset in one go. clearOwn also removes each table's own adjustments and own
    /// low cuts (volume kept), so the tables sound exactly like the preset.
    /// </summary>
    public void PutOnPreset(IEnumerable<string> tables, int index, bool clearOwn, long nowMs)
    {
        var preset = Presets.Index(index);
        Store(tables.Distinct().Select(name =>
        {
            var t = _book.Get(name) with { Preset = preset };
            return clearOwn
                ? t with { BackglassDb = 0, RearDb = 0, FrontDb = 0, SubDb = 0, BackboxLowCut = null, ExciterLowCut = null }
                : t;
        }).ToList(), nowMs);
    }

    // --- The menu's Save page (each with its own undo point, except BackToPreset: the caller sets it) ---

    /// <summary>The table sounds like its preset again: own adjustments 0, own low cuts gone. Volume and preset kept.</summary>
    public void BackToPreset(string table, long nowMs) =>
        Store([_book.Get(table) with { BackglassDb = 0, RearDb = 0, FrontDb = 0, SubDb = 0, BackboxLowCut = null, ExciterLowCut = null }], nowMs);

    /// <summary>
    /// The table's preset takes the levels and low cuts this table gets right now (preset + own adjustment,
    /// within the limits); the table's own adjustment and low cuts are cleared, so it sounds the same.
    /// Every other table on that preset follows, keeping its own adjustment on top. Undo restores both.
    /// </summary>
    public void SaveToPreset(string table, long nowMs)
    {
        var t = _book.Get(table);
        var (index, gets) = (Presets.Index(t.Preset), Effective(t));
        _undo = new UndoPoint(new() { [table] = _book.Find(table) }, SettingsNow());
        ReplacePreset(index, _presets[index] with
        {
            BackboxDb = gets.BackglassDb, FrontDb = gets.FrontDb, RearDb = gets.RearDb,
            BackboxCut = gets.BackboxLowCut, ExciterCut = gets.ExciterLowCut,
        }, nowMs);
        Store([t with { BackglassDb = 0, RearDb = 0, FrontDb = 0, BackboxLowCut = null, ExciterLowCut = null }], nowMs);
    }

    /// <summary>Every table (the System row too, so new tables follow) moves to this preset; own adjustments stay. Undo puts them back.</summary>
    public void PutAllOnPreset(int index, long nowMs)
    {
        var names = _book.All().Select(t => t.Name).ToList();
        SaveUndoPoint(names);
        PutOnPreset(names, index, clearOwn: false, nowMs);
    }

    /// <summary>One value of a preset from the window. Levels stay within the limits (no value = 0); low cuts as given.</summary>
    public void SetPresetValue(int index, PresetField field, int? value, long nowMs)
    {
        if (index < 0 || index >= Presets.Count) return;
        var p = _presets[index];
        var db = Math.Clamp(value ?? 0, -data.SsfLimitDb, data.SsfBoostLimitDb);
        ReplacePreset(index, field switch
        {
            PresetField.Backbox => p with { BackboxDb = db },
            PresetField.Front => p with { FrontDb = db },
            PresetField.Rear => p with { RearDb = db },
            PresetField.BackboxCut => p with { BackboxCut = value },
            _ => p with { ExciterCut = value },
        }, nowMs);
    }

    public void RenamePreset(int index, string name, long nowMs)
    {
        if (index < 0 || index >= Presets.Count) return;
        ReplacePreset(index, _presets[index] with { Name = Presets.Named(name, index) }, nowMs);
    }

    /// <summary>Copies one preset's levels and low cuts into another; the target keeps its name.</summary>
    public void CopyPreset(int from, int to, long nowMs)
    {
        if (from < 0 || from >= Presets.Count || to < 0 || to >= Presets.Count) return;
        ReplacePreset(to, _presets[from] with { Name = _presets[to].Name }, nowMs);
    }

    /// <summary>Saves a changed preset; the file is rewritten only when the running table is on it and its sound changed.</summary>
    private void ReplacePreset(int index, Preset next, long nowMs)
    {
        var before = _presets[index];
        if (next == before) return;
        _presets = [.. _presets.Select((p, i) => i == index ? next : p)];
        _writes.DataChanged(nowMs);
        if (Presets.Index(Current.Preset) == index && next with { Name = before.Name } != before) _writes.IncludeChanged(nowMs);
    }

    private Preset PresetOf(TableLevel t) => _presets[Presets.Index(t.Preset)];

    /// <summary>What the table really gets: preset + own adjustment within the limits, low cuts filled in.</summary>
    private TableLevel Effective(TableLevel t) => PresetLevels.Effective(t, PresetOf(t), data.SsfLimitDb, data.SsfBoostLimitDb);

    public void SetGlobal(int level, long nowMs) => SetLevel(data with { GlobalVolume = Math.Clamp(level, 0, 100) }, nowMs);

    public void SetNight(int level, long nowMs) => SetLevel(data with { NightVolume = Math.Clamp(level, 0, 100) }, nowMs);

    public void SetNightMode(bool on)
    {
        if (NightMode == on) return;
        NightMode = on;
        ApplyVolume();
    }

    /// <summary>One table value from the window, applied to the table as it is now (keeps changes made meanwhile).</summary>
    public void SetTableValue(string table, LevelField field, int value, long nowMs)
    {
        var t = _book.Get(table);
        SetLevels(field switch
        {
            LevelField.Volume => t with { Volume = value },
            LevelField.Backglass => t with { BackglassDb = value },
            LevelField.Rear => t with { RearDb = value },
            _ => t with { FrontDb = value },
        }, nowMs);
    }

    /// <summary>One table's low cut for a group (see LowCutChoices); the file is rewritten only if that table is running.</summary>
    public void SetLowCut(string table, LowCutGroup group, int? value, long nowMs)
    {
        var t = _book.Get(table);
        SetLevels(group == LowCutGroup.Backbox ? t with { BackboxLowCut = value } : t with { ExciterLowCut = value }, nowMs);
    }

    /// <summary>Cabinet sound settings (low cut mode, 250 Hz dip, jack swap); nothing happens when unchanged.</summary>
    public void SetSound(SoundSettings sound, long nowMs)
    {
        if (sound == data.SoundOrDefault) return;
        data = data with { Sound = sound };
        _writes.IncludeChanged(nowMs);
        _writes.DataChanged(nowMs);
    }

    /// <summary>
    /// Another sound card output for the table volume (Sound tab); nothing happens when it is the same one.
    /// The remembered driver belonged to the old card, so it is forgotten (see ChannelCheckAdvice).
    /// </summary>
    public void SetSoundCard(string id, string name, long nowMs)
    {
        if (id == data.DeviceId) return;
        data = data with { DeviceId = id, DeviceName = name, DeviceDriver = null };
        output.UseSoundCard(id, name);
        ApplyVolume();
        _writes.DataChanged(nowMs);
    }

    private void StepLowCut(LowCutGroup group, int direction, long nowMs)
    {
        var current = group == LowCutGroup.Backbox ? Current.BackboxLowCut : Current.ExciterLowCut;
        SetLowCut(CurrentTable, group, LowCutChoices.Step(current, direction), nowMs);
    }

    /// <summary>One calibration group from the window (keeps the other groups as they are now).</summary>
    public void SetCalibrationGroup(SsfGroup group, int value, long nowMs)
    {
        var c = data.Calibration;
        SetCalibration(group switch
        {
            SsfGroup.Backglass => c with { Backglass = value },
            SsfGroup.Rear => c with { Rear = value },
            SsfGroup.Front => c with { Front = value },
            _ => c with { Sub = value },
        }, nowMs);
    }

    /// <summary>Cabinet calibration, each group -30..+10 dB.</summary>
    public void SetCalibration(GroupLevels c, long nowMs)
    {
        var next = ClampCalibration(c);
        if (next == data.Calibration) return;
        data = data with { Calibration = next };
        _writes.IncludeChanged(nowMs);
        _writes.DataChanged(nowMs);
    }

    /// <summary>One overlay's placement (pop-up or menu); nothing happens when it is unchanged.</summary>
    public void SetOverlay(OverlayKind kind, OverlayPlacement p, long nowMs)
    {
        var current = data.Overlays ?? OverlayLayout.Defaults([]);
        if (current.Get(kind) == p) return;
        data = data with { Overlays = current.With(kind, p) };
        _writes.DataChanged(nowMs);
    }

    /// <summary>The pop-up's shortcut hint line on or off; nothing happens when it is unchanged.</summary>
    public void SetShowHint(bool show, long nowMs)
    {
        var current = data.Overlays ?? OverlayLayout.Defaults([]);
        if (current.ShowHint == show) return;
        data = data with { Overlays = current with { ShowHint = show } };
        _writes.DataChanged(nowMs);
    }

    public EngineState State
    {
        get
        {
            var (t, e) = (Current, Effective(Current));
            var (c, sub, boost) = (data.Calibration, data.SubConnected, data.SsfBoostLimitDb);
            return new EngineState(CurrentTable, t, EqApoFile.AppliedLevels(e, c, sub, boost),
                EqApoFile.Headroom(e, c, sub, boost), c, data.SsfLimitDb, boost,
                data.GlobalVolume, data.NightVolume, NightMode, _undo is not null, _book.All(),
                data.Overlays ?? OverlayLayout.Defaults([]), data.SoundOrDefault, data.DeviceId, _presets.ToList(),
                Calibrating, data.CalibratedOn,
                CalibrationChangedByHand: data.CalibratedOn is not null && data.CalibratedValues != c, data.ExciterLimit, data.DeviceName,
                data.SpeakerCheck, data.ToolWindow);
        }
    }

    /// <summary>One window gesture's "before": the table rows it touches (null = row didn't exist), or the settings.</summary>
    private sealed record UndoPoint(Dictionary<string, TableLevel?>? Rows,
        (GroupLevels Calibration, int Global, int Night, SoundSettings? Sound, List<Preset> Presets,
            string? CalibratedOn, GroupLevels? CalibratedValues)? Settings);

    private UndoPoint? _undo;

    /// <summary>Before a window gesture on these tables (slider drag start, click). Undo restores only these rows.</summary>
    public void SaveUndoPoint(IEnumerable<string> tables) =>
        _undo = new UndoPoint(tables.Distinct().ToDictionary(n => n, n => _book.Find(n)), null);

    /// <summary>Before a window gesture on calibration / global / night levels / sound settings. Undo restores only those.</summary>
    public void SaveSettingsUndoPoint() => _undo = new UndoPoint(null, SettingsNow());

    private (GroupLevels, int, int, SoundSettings?, List<Preset>, string?, GroupLevels?) SettingsNow() =>
        (data.Calibration, data.GlobalVolume, data.NightVolume, data.Sound, _presets.ToList(),
            data.CalibratedOn, data.CalibratedValues);

    /// <summary>One level; button and tray changes made since, elsewhere, stay.</summary>
    public void Undo(long nowMs)
    {
        if (_undo is not { } u) return;
        _undo = null;
        foreach (var (name, row) in u.Rows ?? [])
        {
            if (row is null) _book.Remove(name); else _book.Set(row);
        }
        if (u.Settings is { } s)
        {
            data = data with
            {
                Calibration = s.Calibration, GlobalVolume = s.Global, NightVolume = s.Night, Sound = s.Sound,
                CalibratedOn = s.CalibratedOn, CalibratedValues = s.CalibratedValues,
            };
            _presets = s.Presets;
        }
        ApplyVolume();
        _writes.IncludeChanged(nowMs);
        _writes.DataChanged(nowMs);
    }

    private void SetLevel(CabSoundData next, long nowMs)
    {
        if (next == data) return;
        var before = ActiveGlobal;
        data = next;
        if (ActiveGlobal != before) ApplyVolume();
        _writes.DataChanged(nowMs);
    }

    private void Store(IReadOnlyList<TableLevel> levels, long nowMs)
    {
        var changed = levels.Where(t => _book.Get(t.Name) != t).ToList();
        if (changed.Count == 0) return;
        foreach (var t in changed) _book.Set(t);
        _writes.DataChanged(nowMs);
        if (changed.Any(t => t.Name == CurrentTable))
        {
            ApplyVolume();
            _writes.IncludeChanged(nowMs);
        }
    }

    public void Tick(long nowMs) => Write(_writes.Due(nowMs));

    /// <summary>
    /// On exit: always write both files, so a write that failed earlier is repaired too. An open calibration
    /// ends first, so the normal file and the table's volume are left behind, never the trial state.
    /// </summary>
    public void Flush()
    {
        if (Calibrating)
        {
            Calibrating = false;
            ApplyVolume();
        }
        _writes.TakeAll();
        Write((true, true));
    }

    public CabSoundData Snapshot() => data with { Tables = _book.All(), Presets = _presets.ToList() };

    /// <summary>Table volume change per press, 1..10 (saved).</summary>
    public void SetVolumeStep(int step, long nowMs)
    {
        data = data with { VolumeStep = Math.Clamp(step, 1, 10) };
        _writes.DataChanged(nowMs);
    }

    private void ChangeVolume(int direction, long nowMs, bool popup)
    {
        var t = _book.ChangeVolume(CurrentTable, direction * data.VolumeStep);
        ApplyVolume();
        if (popup) output.ShowPopup(new PopupInfo(CurrentTable, "Table volume", $"{t.Volume}", false, t.Volume / 100.0));
        _writes.DataChanged(nowMs);
    }

    /// <summary>Global keys change whichever level is active: Night in night mode, else Global.</summary>
    private void ChangeGlobal(int direction, long nowMs, bool popup)
    {
        var level = Math.Clamp(ActiveGlobal + direction * data.VolumeStep, 0, 100);
        data = NightMode ? data with { NightVolume = level } : data with { GlobalVolume = level };
        ApplyVolume();
        if (popup) output.ShowPopup(new PopupInfo(CurrentTable, NightMode ? "Night volume" : "Global volume", $"{level}", false, level / 100.0));
        _writes.DataChanged(nowMs);
    }

    private void ToggleNightMode()
    {
        NightMode = !NightMode;
        ApplyVolume();
        output.ShowPopup(new PopupInfo(CurrentTable, "Night mode", NightMode ? "On" : "Off", false, ActiveGlobal / 100.0));
    }

    private int ActiveGlobal => NightMode ? data.NightVolume : data.GlobalVolume;

    /// <summary>Windows volume = table volume x active global level (PinVol's model).</summary>
    private void ApplyVolume()
    {
        if (Calibrating) return; // the volume belongs to the calibration window's slider
        output.SetVolume((int)Math.Round(_book.Get(CurrentTable).Volume * ActiveGlobal / 100.0, MidpointRounding.AwayFromZero));
    }

    private void ChangeSsf(SsfGroup group, int delta, long nowMs, bool popup)
    {
        var (cut, boost) = (data.SsfLimitDb, data.SsfBoostLimitDb);
        var t = Current;
        var presetDb = PresetLevels.PresetDb(PresetOf(t), group);
        var total = presetDb + Own(t, group);
        // A press that would push preset + own adjustment past a limit changes nothing, so no press is lost on the way back
        var blocked = delta > 0 ? total >= boost : total <= -cut;
        if (!blocked)
        {
            // Stored sum beyond the other limit (old import, or the preset was switched): pull the own adjustment
            // in to the limit first, so this press is heard
            var pulled = Math.Clamp(total, -cut, boost) - presetDb;
            if (pulled != Own(t, group)) _book.Set(WithOwn(t, group, pulled));
            t = _book.ChangeSsf(CurrentTable, group, delta);
        }
        // The pop-up shows what the table really gets: preset + own adjustment
        var e = Effective(t);
        var (name, value) = group switch
        {
            SsfGroup.Backglass => ("Backbox", e.BackglassDb),
            SsfGroup.Front => ("Front exciters", e.FrontDb),
            _ => ("Rear exciters", e.RearDb),
        };
        var level = Math.Clamp((value + cut) / (double)(cut + boost), 0, 1);
        var atLimit = PresetLevels.AtLimit(t, PresetOf(t), group, cut, boost);
        if (popup) output.ShowPopup(new PopupInfo(CurrentTable, name, $"{value:+0;-0;0} dB", atLimit, level));
        _writes.IncludeChanged(nowMs);
        _writes.DataChanged(nowMs);
    }

    private static int Own(TableLevel t, SsfGroup group) => group switch
    {
        SsfGroup.Backglass => t.BackglassDb,
        SsfGroup.Front => t.FrontDb,
        SsfGroup.Rear => t.RearDb,
        _ => t.SubDb,
    };

    private static TableLevel WithOwn(TableLevel t, SsfGroup group, int db) => group switch
    {
        SsfGroup.Backglass => t with { BackglassDb = db },
        SsfGroup.Front => t with { FrontDb = db },
        SsfGroup.Rear => t with { RearDb = db },
        _ => t with { SubDb = db },
    };

    private void Write((bool Include, bool Data) due)
    {
        if (due.Include) output.WriteInclude(Include());
        if (due.Data) output.SaveData(Snapshot());
    }

    private static GroupLevels ClampCalibration(GroupLevels c)
    {
        static int Clamp(int v) => Math.Clamp(v, -30, 10);
        return new GroupLevels(Clamp(c.Backglass), Clamp(c.Rear), Clamp(c.Front), Clamp(c.Sub));
    }

    private string Include()
    {
        if (Calibrating)
        {
            var boost = data.SsfBoostLimitDb;
            return EqApoFile.BuildCalibration(
                new GroupLevels(_trial.Backglass - boost, _trial.Rear - boost, _trial.Front - boost, 0), _trialExciterCut, data.SoundOrDefault);
        }
        return EqApoFile.Build(Effective(_book.Get(CurrentTable)), data.Calibration, data.SoundOrDefault, data.SubConnected, data.SsfBoostLimitDb);
    }
}
