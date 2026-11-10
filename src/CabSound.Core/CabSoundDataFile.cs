using System.Text.Json;

namespace CabSound.Core;

/// <summary>Everything CabSound remembers: cabinet calibration, settings and per-table offsets.</summary>
public sealed record CabSoundData(GroupLevels Calibration, bool SubConnected, int SsfLimitDb, List<TableLevel> Tables)
{
    public static CabSoundData Defaults() => new(new GroupLevels(0, 0, 0, 0), false, 10, []);
}

/// <summary>
/// CabSound.json, kept next to the .exe (the App picks the folder). Readable JSON, saved with
/// SafeFileWriter so a crash mid-save can't corrupt it. Missing file = defaults.
/// </summary>
public static class CabSoundDataFile
{
    public const string FileName = "CabSound.json";

    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public static CabSoundData Load(string path) =>
        File.Exists(path)
            ? JsonSerializer.Deserialize<CabSoundData>(File.ReadAllText(path), Options) ?? CabSoundData.Defaults()
            : CabSoundData.Defaults();

    public static void Save(string path, CabSoundData data) =>
        SafeFileWriter.Write(path, JsonSerializer.Serialize(data, Options));
}
