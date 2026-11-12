namespace CabSound.Core;

/// <summary>
/// Everything the CabSound window shows, taken on the engine thread after each change.
/// Applied = dB actually written for the running table (calibration + offset - headroom).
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
    IReadOnlyList<Preset> Presets)
{
    /// <summary>The preset the running table is on.</summary>
    public Preset CurrentPreset => PresetOf(Levels);

    /// <summary>What the running table really gets: preset + own adjustment within the limits, low cuts filled in.</summary>
    public TableLevel Effective => PresetLevels.Effective(Levels, CurrentPreset, CutLimitDb, BoostLimitDb);

    public Preset PresetOf(TableLevel table) => Presets[Core.Presets.Index(table.Preset)];
}

/// <summary>A table value the window changes.</summary>
public enum LevelField { Volume, Backglass, Rear, Front }
