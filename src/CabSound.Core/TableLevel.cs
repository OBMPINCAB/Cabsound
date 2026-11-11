namespace CabSound.Core;

/// <summary>
/// One table's levels. The first six fields match a row of PinVolTables.ini
/// (Volume2 is PinVol's second level column, kept as-is so nothing is lost on import).
/// SSF levels are in dB: Backglass = L R (backbox), Front = SL SR (exciters near the player),
/// Rear = RL RR (exciters near the backbox). Confirmed per channel on the cabinet (voice check).
/// SubDb is new in CabSound (sub + bass shaker); PinVol has no equivalent, so imports start at 0.
/// BackboxLowCut / ExciterLowCut: this table's low cut (see LowCutChoices); null = cabinet default.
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
    int? ExciterLowCut = null);
