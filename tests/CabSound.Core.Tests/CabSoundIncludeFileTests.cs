using CabSound.Core;
using Xunit;

namespace CabSound.Core.Tests;

public class CabSoundIncludeFileTests
{
    private static readonly GroupLevels NoCalibration = new(0, 0, 0, 0);
    private const int BoostLimitDb = 10;

    [Fact]
    public void Build_WritesTheThreeWiredGroups_LoweredByFixedHeadroom()
    {
        // no calibration, limit 10 -> headroom 10
        var text = CabSoundIncludeFile.Build(new TableLevel("VP.X", 100, 66, -3, -4, -5), NoCalibration, subConnected: false, BoostLimitDb);

        Assert.Contains("Channel: L R\r\nPreamp: -13 DB\r\n", text);
        Assert.Contains("Channel: RL RR\r\nPreamp: -14 DB\r\n", text);
        Assert.Contains("Channel: SL SR\r\nPreamp: -15 DB\r\n", text);
    }

    [Fact]
    public void Build_NoSubLine_WhenJackNotConnected()
    {
        var text = CabSoundIncludeFile.Build(new TableLevel("VP.X", 100, 66, 0, 0, 0, SubDb: -2), NoCalibration, subConnected: false, BoostLimitDb);

        Assert.DoesNotContain("SUB", text);
    }

    [Fact]
    public void Build_WritesSub_WhenJackConnected()
    {
        var text = CabSoundIncludeFile.Build(new TableLevel("VP.X", 100, 66, -3, -4, -5, SubDb: -2), NoCalibration, subConnected: true, BoostLimitDb);

        Assert.Contains("Channel: SUB\r\nPreamp: -12 DB\r\n", text);
    }

    [Fact]
    public void Build_AddsCalibrationToTableOffsets()
    {
        // highest possible group = rear -2 + 10 = 8 -> headroom 8
        var calibration = new GroupLevels(Backglass: -10, Rear: -2, Front: -4, Sub: 0);

        var text = CabSoundIncludeFile.Build(new TableLevel("VP.X", 100, 66, 3, 1, 0), calibration, subConnected: false, BoostLimitDb);

        Assert.Contains("Channel: L R\r\nPreamp: -15 DB\r\n", text);
        Assert.Contains("Channel: RL RR\r\nPreamp: -9 DB\r\n", text);
        Assert.Contains("Channel: SL SR\r\nPreamp: -12 DB\r\n", text);
    }

    [Fact]
    public void Build_PinVolCabinet_HeadroomCoversTheLargestPossibleBoost()
    {
        // PinVol's typical cabinet levels: exciters +10, offset may go to +10 -> headroom 20
        var calibration = new GroupLevels(-10, 10, 10, 0);

        var text = CabSoundIncludeFile.Build(new TableLevel("VP.X", 100, 66, 0, 0, 0), calibration, subConnected: false, BoostLimitDb);

        Assert.Contains("Channel: L R\r\nPreamp: -30 DB\r\n", text);
        Assert.Contains("Channel: RL RR\r\nPreamp: -10 DB\r\n", text);
        Assert.Contains("Channel: SL SR\r\nPreamp: -10 DB\r\n", text);
    }

    [Fact]
    public void Build_BoostLimit3_OnlyCosts3dB()
    {
        var calibration = new GroupLevels(-10, 10, 10, 0);

        var text = CabSoundIncludeFile.Build(new TableLevel("VP.X", 100, 66, 0, 0, 0), calibration, subConnected: false, boostLimitDb: 3);

        Assert.Contains("Channel: L R\r\nPreamp: -23 DB\r\n", text);
        Assert.Contains("Channel: SL SR\r\nPreamp: -3 DB\r\n", text);
    }

    [Theory]
    [InlineData(-2)]
    [InlineData(0)]
    [InlineData(10)]
    public void AppliedLevels_ChangingOneGroup_DoesNotMoveTheOthers(int frontOffset)
    {
        // Owner's bug: raising the exciters made everything quieter (auto headroom lowered the backbox)
        var calibration = new GroupLevels(-10, 10, 10, 0);

        var levels = CabSoundIncludeFile.AppliedLevels(new TableLevel("VP.X", 100, 66, 0, 0, frontOffset), calibration, subConnected: false, BoostLimitDb);

        Assert.Equal(-30, levels.Backglass);
        Assert.Equal(-10, levels.Rear);
        Assert.Equal(-10 + frontOffset, levels.Front);
    }

    [Fact]
    public void AppliedLevels_NeverAboveZero_EvenForAnImportedOffsetBeyondTheLimit()
    {
        var levels = CabSoundIncludeFile.AppliedLevels(new TableLevel("VP.X", 100, 66, 0, 0, 14), NoCalibration, subConnected: false, BoostLimitDb);

        Assert.Equal(0, levels.Front);
        Assert.Equal(-14, levels.Backglass);
    }

    [Fact]
    public void AppliedLevels_IgnoresSubCalibration_WhenJackNotConnected()
    {
        // A sub that isn't written must not make everything else quieter
        var levels = CabSoundIncludeFile.AppliedLevels(new TableLevel("VP.X", 100, 66, -2, 0, 0), new GroupLevels(0, 0, 0, 8), subConnected: false, BoostLimitDb);

        Assert.Equal(-12, levels.Backglass);
        Assert.Equal(-10, levels.Rear);
    }

    [Fact]
    public void Build_HasDoNotEditHeaderAndPostMixStage()
    {
        var lines = CabSoundIncludeFile.Build(new TableLevel("VP.X", 100, 66, 0, 0, 0), NoCalibration, subConnected: false, BoostLimitDb).Split("\r\n");

        Assert.Contains("do not edit", lines[0]);
        Assert.Equal("Stage: post-mix", lines[1]);
    }

    [Fact]
    public void Headroom_IsMaxCalibrationPlusBoost()
    {
        var calibration = new GroupLevels(-10, 10, 10, 0);

        Assert.Equal(13, CabSoundIncludeFile.Headroom(new TableLevel("VP.X", 100, 66, 0, 0, 0), calibration, false, 3));
        Assert.Equal(16, CabSoundIncludeFile.Headroom(new TableLevel("VP.X", 100, 66, 0, 0, 6), calibration, false, 3));
    }
}
