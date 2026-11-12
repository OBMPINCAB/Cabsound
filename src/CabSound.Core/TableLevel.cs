namespace CabSound.Core;

/// <summary>
/// One table's levels. The first six fields match a row of PinVolTables.ini
/// (Volume2 is PinVol's second level column, kept as-is so nothing is lost on import).
/// SSF levels are in dB: Backglass = backbox, Front = exciters near the player, Rear = exciters near
/// the backbox. Which channels those are is decided in EqApoFile (Front = RL RR, as VPX sends them).
/// SubDb is new in CabSound (sub + bass shaker); PinVol has no equivalent, so imports start at 0.
/// The three SSF levels are the table's own adjustment on top of its preset (Preset = 0..5, see Presets).
/// BackboxLowCut / ExciterLowCut: this table's own low cut (see LowCutChoices); null = the preset's cut.
/// </summary>
public sealed record TableLevel(
    string Name,
    int Volume,
    int Volume2,
    int BackglassDb,
    int RearDb,
    int FrontDb,
    int SubDb = 0,
    int? BackboxLowCut = null,
    int? ExciterLowCut = null,
    int Preset = 0);
