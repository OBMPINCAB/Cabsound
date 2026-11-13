using System.Text.Json;
using System.Text.Json.Serialization;

namespace CabSound.Core;

/// <summary>
/// The lowest exciter low cut that stayed clean in the limit check. Cut as the cabinet low-cut choices:
/// null = two 90 Hz cuts, 0 = off, else Hz. MeasuredOn = "yyyy-MM-dd".
/// </summary>
public sealed record ExciterLimit(int? Cut, string MeasuredOn);

/// <summary>The last finished speaker check: its one-line verdict and the date ("yyyy-MM-dd").</summary>
public sealed record SpeakerCheckResult(string Summary, string CheckedOn);

/// <summary>Rotation (0 / 90 / 180 / 270) and top-left of the three cabinet windows (speaker check, wizard, limit check).</summary>
public sealed record ToolWindowPlace(int Rotation, int X, int Y);

/// <summary>Pop-up position/size in screen pixels, and rotation (0/90/180/270) for a rotated cabinet screen.</summary>
public sealed record DisplaySettings(int X, int Y, int Width, int Height, int Rotation)
{
    public static DisplaySettings Default => new(0, 0, 400, 120, 0);
}

/// <summary>
/// Everything CabSound remembers: cabinet calibration, settings and per-table offsets.
/// DeviceId/DeviceName pick the USB card (ID first, name if the ID changed).
/// DeviceDriver = the card's driver at the last start (null until first seen); a change means "check the channels".
/// SwitchOverBackup = config.txt as it was before CabSound took over (kept; going back is done by hand).
/// VolumeStep = table volume change per press (1 precise ... 5 fast).
/// SsfLimitDb = how far a table can cut a group; SsfBoostLimitDb = how far it can boost one
/// (every dB of boost costs a dB of headroom for the whole cabinet).
/// GlobalVolume / NightVolume = PinVol's Global and Night levels (0..100): Windows volume =
/// table volume x the active one / 100.
/// Overlays = pop-up and menu placement (null until first saved; old files load as null).
/// Sound = 250 Hz dip and jack swap written into CabSound.txt (null in old files = defaults); its low-cut
/// fields are only read once, by PresetMigration.
/// Presets = the six presets tables follow (null in old files: PresetMigration makes them).
/// CalibratedOn = date ("yyyy-MM-dd") of the last applied calibration wizard run; CalibratedValues = the
/// calibration it applied (a hand change since then shows as "changed by hand"). ExciterLimit = the lowest
/// clean exciter low cut found by the limit check. All three are missing until the owner has run them.
/// SpeakerCheck = the last finished speaker check (null until one was run).
/// </summary>
public sealed record CabSoundData(
    GroupLevels Calibration,
    bool SubConnected,
    int SsfLimitDb,
    List<TableLevel> Tables,
    string? DeviceId = null,
    string DeviceName = "USB Sound Device",
    DisplaySettings? Display = null,
    string? SwitchOverBackup = null,
    int VolumeStep = 1,
    int SsfBoostLimitDb = 3,
    int GlobalVolume = 100,
    int NightVolume = 100,
    OverlaySettings? Overlays = null,
    SoundSettings? Sound = null,
    string? DeviceDriver = null,
    List<Preset>? Presets = null,
    string? CalibratedOn = null,
    GroupLevels? CalibratedValues = null,
    ExciterLimit? ExciterLimit = null,
    SpeakerCheckResult? SpeakerCheck = null,
    ToolWindowPlace? ToolWindow = null)   // where the cabinet windows were last left, and turned how (null = never set)
{
    public static CabSoundData Defaults() => new(new GroupLevels(0, 0, 0, 0), false, 10, []);

    [JsonIgnore]
    public DisplaySettings DisplayOrDefault => Display ?? DisplaySettings.Default;

    [JsonIgnore]
    public SoundSettings SoundOrDefault => Sound ?? new SoundSettings();
}

/// <summary>
/// CabSound.json, kept next to the .exe (the App picks the folder). Readable JSON, saved with
/// SafeFileWriter so a crash mid-save can't corrupt it. Missing file = defaults; unreadable file
/// throws (never silently replaced, so no levels are lost).
/// </summary>
public static class CabSoundDataFile
{
    public const string FileName = "CabSound.json";

    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public static CabSoundData Load(string path)
    {
        if (!File.Exists(path)) return CabSoundData.Defaults();
        try
        {
            return JsonSerializer.Deserialize<CabSoundData>(File.ReadAllText(path), Options)
                ?? throw new InvalidDataException($"{path} is empty");
        }
        catch (JsonException e)
        {
            throw new InvalidDataException($"{path} can't be read: {e.Message}", e);
        }
    }

    public static void Save(string path, CabSoundData data) =>
        SafeFileWriter.Write(path, JsonSerializer.Serialize(data, Options));
}
