using System.Text.Json;
using System.Text.Json.Serialization;

namespace CabSound.Core;

/// <summary>Pop-up position/size in screen pixels, and rotation (0/90/180/270) for a rotated cabinet screen.</summary>
public sealed record DisplaySettings(int X, int Y, int Width, int Height, int Rotation)
{
    public static DisplaySettings Default => new(0, 0, 400, 120, 0);
}

/// <summary>
/// Everything CabSound remembers: cabinet calibration, settings and per-table offsets.
/// DeviceId/DeviceName pick the USB card (ID first, name if the ID changed).
/// SwitchOverBackup = config.txt as it was under PinVol, for rolling back.
/// VolumeStep = table volume change per press (1 precise ... 5 fast).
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
    int VolumeStep = 1)
{
    public static CabSoundData Defaults() => new(new GroupLevels(0, 0, 0, 0), false, 10, []);

    [JsonIgnore]
    public DisplaySettings DisplayOrDefault => Display ?? DisplaySettings.Default;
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
