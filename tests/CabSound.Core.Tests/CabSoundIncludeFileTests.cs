using CabSound.Core;
using Xunit;

namespace CabSound.Core.Tests;

public class CabSoundIncludeFileTests
{
    private static readonly GroupLevels NoCalibration = new(0, 0, 0, 0);

    [Fact]
    public void Build_WritesTheThreeWiredGroups()
    {
        var text = CabSoundIncludeFile.Build(new TableLevel("VP.X", 100, 66, -3, -4, -5), NoCalibration, subConnected: false);

        Assert.Contains("Channel: L R\r\nPreamp: -3 DB\r\n", text);
        Assert.Contains("Channel: RL RR\r\nPreamp: -4 DB\r\n", text);
        Assert.Contains("Channel: SL SR\r\nPreamp: -5 DB\r\n", text);
    }

    [Fact]
    public void Build_NoSubLine_WhenJackNotConnected()
    {
        var text = CabSoundIncludeFile.Build(new TableLevel("VP.X", 100, 66, 0, 0, 0, SubDb: -2), NoCalibration, subConnected: false);

        Assert.DoesNotContain("SUB", text);
    }

    [Fact]
    public void Build_WritesSub_WhenJackConnected()
    {
        var text = CabSoundIncludeFile.Build(new TableLevel("VP.X", 100, 66, -3, -4, -5, SubDb: -2), NoCalibration, subConnected: true);

        Assert.Contains("Channel: SUB\r\nPreamp: -2 DB\r\n", text);
    }

    [Fact]
    public void Build_AddsCalibrationToTableOffsets()
    {
        var calibration = new GroupLevels(Backglass: -10, Rear: -2, Front: -4, Sub: 0);

        var text = CabSoundIncludeFile.Build(new TableLevel("VP.X", 100, 66, 3, 1, 0), calibration, subConnected: false);

        Assert.Contains("Channel: L R\r\nPreamp: -7 DB\r\n", text);
        Assert.Contains("Channel: RL RR\r\nPreamp: -1 DB\r\n", text);
        Assert.Contains("Channel: SL SR\r\nPreamp: -4 DB\r\n", text);
    }

    [Fact]
    public void Build_Boosts_AreOffsetSoNothingGoesAboveZero()
    {
        // PinVol's typical cabinet levels as calibration, table at 0 / 0 / 0
        var calibration = new GroupLevels(-10, 10, 10, 0);

        var text = CabSoundIncludeFile.Build(new TableLevel("VP.X", 100, 66, 0, 0, 0), calibration, subConnected: false);

        Assert.Contains("Channel: L R\r\nPreamp: -20 DB\r\n", text);
        Assert.Contains("Channel: RL RR\r\nPreamp: 0 DB\r\n", text);
        Assert.Contains("Channel: SL SR\r\nPreamp: 0 DB\r\n", text);
    }

    [Fact]
    public void AppliedLevels_KeepsBalanceBetweenGroups()
    {
        var t = new TableLevel("VP.X", 100, 66, -6, 4, 2, SubDb: 1);
        var levels = CabSoundIncludeFile.AppliedLevels(t, NoCalibration, subConnected: true);

        Assert.Equal(4 - (-6), levels.Rear - levels.Backglass);
        Assert.Equal(4 - 2, levels.Rear - levels.Front);
        Assert.Equal(4 - 1, levels.Rear - levels.Sub);
        Assert.Equal(0, new[] { levels.Backglass, levels.Rear, levels.Front, levels.Sub }.Max());
    }

    [Fact]
    public void AppliedLevels_IgnoresSubBoost_WhenJackNotConnected()
    {
        // A sub boost that isn't written must not make everything else quieter
        var levels = CabSoundIncludeFile.AppliedLevels(new TableLevel("VP.X", 100, 66, -2, 0, 0, SubDb: 8), NoCalibration, subConnected: false);

        Assert.Equal(-2, levels.Backglass);
        Assert.Equal(0, levels.Rear);
    }

    [Fact]
    public void Build_HasDoNotEditHeaderAndPostMixStage()
    {
        var lines = CabSoundIncludeFile.Build(new TableLevel("VP.X", 100, 66, 0, 0, 0), NoCalibration, subConnected: false).Split("\r\n");

        Assert.Contains("do not edit", lines[0]);
        Assert.Equal("Stage: post-mix", lines[1]);
    }
}
