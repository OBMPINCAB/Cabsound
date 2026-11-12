using CabSound.Core;
using Xunit;

namespace CabSound.Core.Tests;

/// <summary>Calibration in the engine: the wizard's date and values, and calibration mode.</summary>
public class CabSoundEngineCalibrationTests
{
    private const string Table = "VP.Some Table";

    private sealed class FakeOutput : IEngineOutput
    {
        public List<int> Volumes { get; } = [];
        public List<string> Includes { get; } = [];
        public List<CabSoundData> Saves { get; } = [];
        public List<PopupInfo> Popups { get; } = [];
        public int Calls => Volumes.Count + Includes.Count + Saves.Count + Popups.Count;

        public void SetVolume(int percent) => Volumes.Add(percent);
        public void WriteInclude(string text) => Includes.Add(text);
        public void SaveData(CabSoundData data) => Saves.Add(data);
        public void ShowPopup(PopupInfo info) => Popups.Add(info);
    }

    /// <summary>Calibration backbox -12, exciters 0; boost limit 6. System volume 80, the table's 40; global 50.</summary>
    private static CabSoundData Data() =>
        new(new GroupLevels(-12, 0, 0, 0), false, 10,
            [new TableLevel("System", 80, 66, 0, 0, 0), new TableLevel(Table, 40, 66, 2, 0, -1)])
        {
            SsfBoostLimitDb = 6, GlobalVolume = 50, Presets = Presets.Defaults(null, null),
        };

    private static (CabSoundEngine Engine, FakeOutput Out) Engine(CabSoundData? data = null)
    {
        var output = new FakeOutput();
        return (new CabSoundEngine(data ?? Data(), output), output);
    }

    // --- What the Calibration tab shows ---

    [Fact]
    public void State_NeverCalibrated_ShowsNoDate_NotChangedByHand()
    {
        var (engine, _) = Engine();

        engine.SetCalibrationGroup(SsfGroup.Front, -1, 0);

        Assert.Null(engine.State.CalibratedOn);
        Assert.False(engine.State.CalibrationChangedByHand);
        Assert.Null(engine.State.ExciterLimit);
        Assert.False(engine.State.Calibrating);
    }

    [Fact]
    public void State_ShowsCalibrationInfo()
    {
        var data = Data() with
        {
            CalibratedOn = "2026-11-12", CalibratedValues = new GroupLevels(-12, 0, 0, 0), ExciterLimit = new ExciterLimit(60, "2026-11-12"),
        };
        var (engine, _) = Engine(data);

        Assert.Equal("2026-11-12", engine.State.CalibratedOn);
        Assert.False(engine.State.CalibrationChangedByHand);
        Assert.Equal(new ExciterLimit(60, "2026-11-12"), engine.State.ExciterLimit);

        engine.SetCalibrationGroup(SsfGroup.Front, -1, 0);

        Assert.Equal("2026-11-12", engine.State.CalibratedOn);
        Assert.True(engine.State.CalibrationChangedByHand);
    }
}
