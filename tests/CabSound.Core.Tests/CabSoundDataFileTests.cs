using CabSound.Core;
using Xunit;

namespace CabSound.Core.Tests;

public sealed class CabSoundDataFileTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("cabsound-test-").FullName;

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    private static CabSoundData Sample() => new(
        Calibration: new GroupLevels(-10, 10, 10, 0),
        SubConnected: false,
        SsfLimitDb: 10,
        Tables: [new TableLevel("System", 100, 66, 0, 0, 0), new TableLevel("VP.Totan", 80, 66, 20, -1, 0, SubDb: 2)]);

    [Fact]
    public void SaveThenLoad_RoundTrips()
    {
        var path = Path.Combine(_dir, CabSoundDataFile.FileName);

        CabSoundDataFile.Save(path, Sample());
        var loaded = CabSoundDataFile.Load(path);

        Assert.Equal(Sample().Calibration, loaded.Calibration);
        Assert.Equal(Sample().SubConnected, loaded.SubConnected);
        Assert.Equal(Sample().SsfLimitDb, loaded.SsfLimitDb);
        Assert.Equal(Sample().Tables, loaded.Tables);
    }

    [Fact]
    public void Load_MissingFile_GivesDefaults()
    {
        var loaded = CabSoundDataFile.Load(Path.Combine(_dir, "nope.json"));

        Assert.Equal(new GroupLevels(0, 0, 0, 0), loaded.Calibration);
        Assert.False(loaded.SubConnected);
        Assert.Equal(10, loaded.SsfLimitDb);
        Assert.Equal(3, loaded.SsfBoostLimitDb);
        Assert.Equal(100, loaded.GlobalVolume);
        Assert.Equal(100, loaded.NightVolume);
        Assert.Empty(loaded.Tables);
    }

    [Fact]
    public void Load_OldFileWithoutNewLevels_GetsDefaults()
    {
        var path = Path.Combine(_dir, CabSoundDataFile.FileName);
        File.WriteAllText(path, """
            { "Calibration": { "Backglass": -10, "Rear": 10, "Front": 10, "Sub": 0 },
              "SubConnected": false, "SsfLimitDb": 10, "Tables": [] }
            """);

        var loaded = CabSoundDataFile.Load(path);
        Assert.Equal(3, loaded.SsfBoostLimitDb);
        Assert.Equal(100, loaded.GlobalVolume);
        Assert.Equal(100, loaded.NightVolume);
    }

    [Fact]
    public void Save_IsReadableText_WithTableNames()
    {
        var path = Path.Combine(_dir, CabSoundDataFile.FileName);

        CabSoundDataFile.Save(path, Sample());

        var text = File.ReadAllText(path);
        Assert.Contains("\"VP.Totan\"", text);
        Assert.DoesNotContain("DisplayOrDefault", text);
        Assert.Contains("\n", text);
    }

    [Fact]
    public void SaveThenLoad_RoundTripsNewFields()
    {
        var path = Path.Combine(_dir, CabSoundDataFile.FileName);
        var data = Sample() with
        {
            DeviceId = "{0.0.0.00000000}.{bb89ed76-1f3d-464e-8683-657bd8800e61}",
            Display = new DisplaySettings(3610, 50, 180, 2035, 90),
            SwitchOverBackup = @"C:\x\config.txt.20261110-060116.bak",
        };

        CabSoundDataFile.Save(path, data);
        var loaded = CabSoundDataFile.Load(path);

        Assert.Equal(data.DeviceId, loaded.DeviceId);
        Assert.Equal(data.DeviceName, loaded.DeviceName);
        Assert.Equal(data.Display, loaded.Display);
        Assert.Equal(data.SwitchOverBackup, loaded.SwitchOverBackup);
    }

    [Fact]
    public void Load_OldFileWithoutNewFields_UsesDefaults()
    {
        var path = Path.Combine(_dir, CabSoundDataFile.FileName);
        File.WriteAllText(path, """
            { "Calibration": { "Backglass": -10, "Rear": 10, "Front": 10, "Sub": 0 },
              "SubConnected": false, "SsfLimitDb": 10, "Tables": [] }
            """);

        var loaded = CabSoundDataFile.Load(path);

        Assert.Null(loaded.DeviceId);
        Assert.Equal(1, loaded.VolumeStep);
        Assert.Equal("USB Sound Device", loaded.DeviceName);
        Assert.Equal(DisplaySettings.Default, loaded.DisplayOrDefault);
        Assert.Equal(-10, loaded.Calibration.Backglass);
    }

    [Fact]
    public void Load_CorruptFile_Throws()
    {
        var path = Path.Combine(_dir, CabSoundDataFile.FileName);
        File.WriteAllText(path, "{ not json");

        var e = Assert.Throws<InvalidDataException>(() => CabSoundDataFile.Load(path));
        Assert.Contains(path, e.Message);
    }

    [Fact]
    public void FileName_IsCabSoundJson()
    {
        Assert.Equal("CabSound.json", CabSoundDataFile.FileName);
    }
}
