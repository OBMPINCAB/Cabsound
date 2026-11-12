using CabSound.Core;
using Xunit;

namespace CabSound.Core.Tests;

public class PresetLevelsTests
{
    private static readonly TableLevel T = new("VP.A", 100, 66, BackglassDb: 1, RearDb: -2, FrontDb: 3);

    [Fact]
    public void Effective_AddsThePresetToTheTablesOwnAdjustment()
    {
        var e = PresetLevels.Effective(T, new Preset("P", BackboxDb: 2, FrontDb: 1, RearDb: -3), 10, 6);

        Assert.Equal((3, 4, -5), (e.BackglassDb, e.FrontDb, e.RearDb));
        Assert.Equal(("VP.A", 100, 66), (e.Name, e.Volume, e.Volume2));
    }

    [Fact]
    public void Effective_StopsAtTheLimits_AndLeavesTheTableUntouched()
    {
        var e = PresetLevels.Effective(T, new Preset("P", BackboxDb: 6, FrontDb: 6, RearDb: -10), 10, 6);

        Assert.Equal((6, 6, -10), (e.BackglassDb, e.FrontDb, e.RearDb));
        Assert.Equal(3, T.FrontDb);
        Assert.True(PresetLevels.AtLimit(T, new Preset("P", FrontDb: 6), SsfGroup.Front, 10, 6));
        Assert.True(PresetLevels.AtLimit(T, new Preset("P", RearDb: -8), SsfGroup.Rear, 10, 6));
        Assert.False(PresetLevels.AtLimit(T, new Preset("P"), SsfGroup.Front, 10, 6));
        Assert.False(PresetLevels.AtLimit(T, new Preset("P", FrontDb: 6), SsfGroup.Sub, 10, 6));
    }

    [Fact]
    public void Effective_OldAdjustmentBeyondTheRange_IsStillLimited() =>
        Assert.Equal(6, PresetLevels.Effective(T with { FrontDb = 10 }, new Preset("P"), 10, 6).FrontDb);

    [Fact]
    public void Effective_LowCut_TheTablesOwnWins_ElseThePresets()
    {
        var p = new Preset("P", BackboxCut: 40, ExciterCut: 0);

        var e = PresetLevels.Effective(T with { ExciterLowCut = 120 }, p, 10, 6);

        Assert.Equal((40, 120), (e.BackboxLowCut, e.ExciterLowCut));
        Assert.Null(PresetLevels.Effective(T, new Preset("P"), 10, 6).BackboxLowCut); // two 90 Hz cuts
    }

    [Fact]
    public void PresetDb_IsThePresetsLevelForTheGroup()
    {
        var p = new Preset("P", BackboxDb: 1, FrontDb: 2, RearDb: 3);

        Assert.Equal((1, 2, 3, 0), (PresetLevels.PresetDb(p, SsfGroup.Backglass), PresetLevels.PresetDb(p, SsfGroup.Front),
            PresetLevels.PresetDb(p, SsfGroup.Rear), PresetLevels.PresetDb(p, SsfGroup.Sub)));
    }
}
