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
        Assert.Empty(loaded.Tables);
    }

    [Fact]
    public void Save_IsReadableText_WithTableNames()
    {
        var path = Path.Combine(_dir, CabSoundDataFile.FileName);

        CabSoundDataFile.Save(path, Sample());

        var text = File.ReadAllText(path);
        Assert.Contains("\"VP.Totan\"", text);
        Assert.Contains("\n", text);
    }

    [Fact]
    public void FileName_IsCabSoundJson()
    {
        Assert.Equal("CabSound.json", CabSoundDataFile.FileName);
    }
}
