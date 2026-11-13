namespace CabSound.Core;

/// <summary>
/// Everything the CabSound window shows, taken on the engine thread after each change.
/// Applied = dB actually written for the running table (calibration + offset - headroom).
/// Calibrating = a calibration window is open (trial levels are written, keys do nothing).
/// CalibratedOn = date of the last applied wizard run (null = never); CalibrationChangedByHand = a slider
/// changed the calibration since. ExciterLimit = the measured rattle limit (null = not measured).
/// SpeakerCheck = the last finished speaker check (null = never run).
/// </summary>
public sealed record EngineState(
    string Table,
    TableLevel Levels,
    GroupLevels Applied,
    int HeadroomDb,
    GroupLevels Calibration,
    int CutLimitDb,
    int BoostLimitDb,
    int GlobalVolume,
    int NightVolume,
    bool NightMode,
    bool CanUndo,
    IReadOnlyList<TableLevel> Tables,
    OverlaySettings Overlays,
    SoundSettings Sound,
    string? SoundCardId,
    IReadOnlyList<Preset> Presets,
    bool Calibrating,
    string? CalibratedOn,
    bool CalibrationChangedByHand,
    ExciterLimit? ExciterLimit,
    string SoundCardName,
    SpeakerCheckResult? SpeakerCheck = null,
    ToolWindowPlace? ToolWindow = null)   // place and rotation of the cabinet windows (null = never set)
{
    /// <summary>The preset the running table is on.</summary>
    public Preset CurrentPreset => PresetOf(Levels);

    /// <summary>What the running table really gets: preset + own adjustment within the limits, low cuts filled in.</summary>
    public TableLevel Effective => PresetLevels.Effective(Levels, CurrentPreset, CutLimitDb, BoostLimitDb);

    public Preset PresetOf(TableLevel table) => Presets[Core.Presets.Index(table.Preset)];

    /// <summary>A table is running (anything other than System or PinUP Popper).</summary>
    public bool TableRunning => Table is not (PinVolImport.SystemRow or CabSoundEngine.PopperRow);
}

/// <summary>A table value the window changes.</summary>
public enum LevelField { Volume, Backglass, Rear, Front }
