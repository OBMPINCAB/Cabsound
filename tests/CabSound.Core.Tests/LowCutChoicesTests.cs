using CabSound.Core;
using Xunit;

namespace CabSound.Core.Tests;

/// <summary>The rattle rule: Off or under 60 Hz on exciters is risky; backbox never is.</summary>
public class LowCutChoicesTests
{
    [Theory]
    [InlineData(0, true)]
    [InlineData(40, true)]
    [InlineData(50, true)]
    [InlineData(60, false)]
    [InlineData(90, false)]
    [InlineData(120, false)]
    [InlineData(150, false)]
    [InlineData(null, false)]
    public void IsRisky_ExcitersUnder60OrOff(int? cut, bool risky)
    {
        Assert.Equal(risky, LowCutChoices.IsRisky(LowCutGroup.Exciters, cut));
        Assert.False(LowCutChoices.IsRisky(LowCutGroup.Backbox, cut));
    }

    [Fact]
    public void IsRisky_SoundOverload_UsesTablesOwnCutElseCabinets()
    {
        var exciter40 = new SoundSettings(ExciterCut: 40);
        var exciter90 = new SoundSettings(ExciterCut: 90);

        Assert.True(LowCutChoices.IsRisky(exciter40, LowCutGroup.Exciters, null));   // cabinet's 40 Hz
        Assert.False(LowCutChoices.IsRisky(exciter40, LowCutGroup.Exciters, 90));    // table's own cut wins
        Assert.True(LowCutChoices.IsRisky(exciter90, LowCutGroup.Exciters, 40));     // table's own cut is risky
        Assert.False(LowCutChoices.IsRisky(exciter90, LowCutGroup.Exciters, null));  // cabinet's 90 Hz
        Assert.False(LowCutChoices.IsRisky(new SoundSettings(BackboxCut: 0), LowCutGroup.Backbox, null));
    }
}
