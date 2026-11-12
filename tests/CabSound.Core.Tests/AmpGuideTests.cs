using CabSound.Core;
using Xunit;

namespace CabSound.Core.Tests;

public class AmpGuideTests
{
    private static readonly GroupLevels Cabinet = new(Backglass: -12, Rear: 10, Front: 10, Sub: 0);

    [Fact]
    public void Steps_AreEight_AndNameTheAmpsKnobs()
    {
        var s = AmpGuide.Steps(Cabinet);

        Assert.Equal(8, s.Count);
        Assert.Contains("preset Default", s[0]);
        Assert.Contains("Master", s[1]);
        Assert.Contains("Speaker (backbox)", s[2]);
        Assert.Contains("Front volume", s[3]);
        Assert.Contains("Back volume", s[4]);
        Assert.Contains("Sub volume", s[5]);
        Assert.Contains("Shaker volume", s[5]);
        Assert.Contains("Sub freq", s[5]);
        Assert.Contains("Shaker freq", s[5]);
        Assert.Contains("table volume", s[6]);
    }

    [Fact]
    public void LastStep_UsesTheCabinetsOwnNumbers()
    {
        var last = AmpGuide.Steps(Cabinet)[7];

        Assert.Contains("backbox -12", last);
        Assert.Contains("+10", last);
        Assert.Contains("Speaker", last);
    }

    [Fact]
    public void LastStep_ALowExciterGroup_NamesItsKnob()
    {
        Assert.Contains("Back volume", AmpGuide.Steps(new GroupLevels(0, -8, 0, 0))[7]);
        Assert.Contains("Front volume", AmpGuide.Steps(new GroupLevels(0, 0, -8, 0))[7]);
    }

    [Fact]
    public void LastStep_EvenCalibration_SaysNothingToFix()
    {
        Assert.Contains("already even", AmpGuide.Steps(new GroupLevels(0, 0, 0, 0))[7]);
        Assert.Contains("already even", AmpGuide.Steps(new GroupLevels(5, 10, 10, 0))[7]); // 5 dB apart is close enough
    }

    [Fact]
    public void Offer_SaysWhatChanged() => Assert.Contains("3 dB quieter", AmpGuide.Offer);
}
