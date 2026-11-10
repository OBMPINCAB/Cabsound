namespace CabSound.Core;

/// <summary>
/// One table's levels. The first six fields match a row of PinVolTables.ini
/// (Volume2 is PinVol's second level column, kept as-is so nothing is lost on import).
/// SSF levels are in dB: Backglass = L R, Rear = RL RR, Front = SL SR (PinVol's names).
/// On this cabinet (VPX 6-channel mode) RL RR are the exciters near the player and SL SR the
/// ones near the backbox, so the UI calls RearDb "Front exciters" and FrontDb "Rear exciters".
/// SubDb is new in CabSound (sub + bass shaker); PinVol has no equivalent, so imports start at 0.
/// </summary>
public sealed record TableLevel(
    string Name,
    int Volume,
    int Volume2,
    int BackglassDb,
    int RearDb,
    int FrontDb,
    int SubDb = 0);
