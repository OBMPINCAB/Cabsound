using System.Globalization;
using CabSound.Core;
using Xunit;

namespace CabSound.Core.Tests;

public class CalibrationMathTests
{
    [Theory]
    [InlineData("75", 75.0)]
    [InlineData("74.5", 74.5)]
    [InlineData("74,5", 74.5)]
    [InlineData(" 74,5 ", 74.5)]
    [InlineData("74.56", 74.6)]
    [InlineData("74.55", 74.6)]
    [InlineData("30", 30.0)]
    [InlineData("110", 110.0)]
    public void ParseReading_AcceptsANumberInRange(string text, double expected)
    {
        Assert.Equal(expected, CalibrationMath.ParseReading(text));
    }

    [Theory]
    [InlineData("29.9")]
    [InlineData("110.1")]
    [InlineData("75 dB")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    [InlineData("-")]
    [InlineData("-75")]
    [InlineData("1e2")]
    [InlineData("7 5")]
    [InlineData("75.")]
    [InlineData(".5")]
    [InlineData("74,5.1")]
    [InlineData("1234")]
    public void ParseReading_RefusesEverythingElse(string? text)
    {
        Assert.Null(CalibrationMath.ParseReading(text));
    }

    [Theory]
    [InlineData("de-DE")]
    [InlineData("en-US")]
    public void ParseReading_DoesNotDependOnThePcsCulture(string culture)
    {
        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo(culture);
            Assert.Equal(74.5, CalibrationMath.ParseReading("74.5"));
            Assert.Equal(74.5, CalibrationMath.ParseReading("74,5"));
        }
        finally { CultureInfo.CurrentCulture = before; }
    }

    [Fact]
    public void Median_OfThree()
    {
        Assert.Equal(71, CalibrationMath.Median([70, 72, 71]));
    }

    [Fact]
    public void Median_OfFour_DropsTheOneFarthestOut()
    {
        Assert.Equal(71, CalibrationMath.Median([70, 71, 72, 80]));
        Assert.Equal(72, CalibrationMath.Median([60, 71, 72, 73]));
    }

    [Fact]
    public void Median_OfFour_Tie_DropsTheHighest()
    {
        Assert.Equal(71, CalibrationMath.Median([70, 71, 72, 73]));
    }

    [Fact]
    public void Spread_OfThree_IsHighestMinusLowest()
    {
        Assert.Equal(2.0, CalibrationMath.Spread([70, 72, 71]));
    }

    [Fact]
    public void Spread_OfFour_UsesTheSameThreeAsMedian()
    {
        Assert.Equal(2.0, CalibrationMath.Spread([70, 71, 72, 80]));
    }

    [Fact]
    public void Spread_HasNoFloatingPointDust()
    {
        Assert.Equal(2.0, CalibrationMath.Spread([73.1, 75.1, 74.0]));
    }

    [Fact]
    public void NewCalibration_QuietestIsZero_OthersAreCut()
    {
        Assert.Equal(new GroupLevels(Backglass: -3, Rear: -2, Front: 0, Sub: 0),
            CalibrationMath.NewCalibration(backbox: 78.4, front: 75.0, rear: 76.6));
    }

    [Fact]
    public void NewCalibration_AllEqual_IsAllZero()
    {
        Assert.Equal(new GroupLevels(0, 0, 0, 0), CalibrationMath.NewCalibration(75, 75, 75));
    }

    [Fact]
    public void NewCalibration_HalfRoundsAwayFromZero()
    {
        Assert.Equal(-3, CalibrationMath.NewCalibration(backbox: 77.5, front: 75.0, rear: 75.0).Backglass);
    }

    [Fact]
    public void NewCalibration_NeverBelowTheFloor()
    {
        Assert.Equal(new GroupLevels(-30, 0, 0, 0), CalibrationMath.NewCalibration(110, 30, 30));
    }

    [Fact]
    public void CheckPasses_AtExactlyTwo()
    {
        Assert.True(CalibrationMath.CheckPasses(75, 77, 76));
        Assert.True(CalibrationMath.CheckPasses(73.1, 75.1, 74));
    }

    [Fact]
    public void CheckFails_AboveTwo()
    {
        Assert.False(CalibrationMath.CheckPasses(75, 77.1, 76));
    }

    [Fact]
    public void Correct_CutsTheGroupThatReadsLouder()
    {
        var trial = new GroupLevels(Backglass: -3, Rear: -2, Front: 0, Sub: 0);

        Assert.Equal(new GroupLevels(Backglass: -5, Rear: -2, Front: 0, Sub: 0),
            CalibrationMath.Correct(trial, backbox: 77.2, front: 75.0, rear: 75.1));
    }

    [Fact]
    public void Correct_ShiftsSoTheHighestIsZero()
    {
        var trial = new GroupLevels(Backglass: 0, Rear: 0, Front: -4, Sub: 0);

        Assert.Equal(new GroupLevels(Backglass: 0, Rear: 0, Front: -2, Sub: 0),
            CalibrationMath.Correct(trial, backbox: 76, front: 74, rear: 76));
    }

    [Fact]
    public void Correct_NeverBelowTheFloor_AndKeepsSub()
    {
        var trial = new GroupLevels(Backglass: -29, Rear: 0, Front: 0, Sub: 5);

        Assert.Equal(new GroupLevels(Backglass: -30, Rear: 0, Front: 0, Sub: 5),
            CalibrationMath.Correct(trial, backbox: 80, front: 75, rear: 75));
    }

    [Fact]
    public void PairDifference_IsLeftMinusRight_OneDecimal()
    {
        Assert.Equal(2.3, CalibrationMath.PairDifference(76.26, 74.0));
        Assert.Equal(-2.0, CalibrationMath.PairDifference(73.1, 75.1));
    }

    [Theory]
    [InlineData(1.9, true)]
    [InlineData(-1.9, true)]
    [InlineData(0, true)]
    [InlineData(2.0, false)]
    [InlineData(-2.0, false)]
    public void PairIsEven_UnderTwoDb(double difference, bool even)
    {
        Assert.Equal(even, CalibrationMath.PairIsEven(difference));
    }
}
