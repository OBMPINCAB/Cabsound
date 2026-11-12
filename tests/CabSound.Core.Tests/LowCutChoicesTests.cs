using CabSound.Core;
using Xunit;

namespace CabSound.Core.Tests;

/// <summary>The rattle rule: today's fixed guess without a measured limit, the measured limit with one.</summary>
public class LowCutChoicesTests
{
    private static ExciterLimit Limit(int? cut) => new(cut, "2026-11-12");

    [Theory]
    [InlineData(0, true)]
    [InlineData(40, true)]
    [InlineData(50, true)]
    [InlineData(60, false)]
    [InlineData(90, false)]
    [InlineData(120, false)]
    [InlineData(150, false)]
    [InlineData(null, false)]
    public void IsRisky_NoLimit_IsTodaysRule(int? cut, bool risky)
    {
        Assert.Equal(risky, LowCutChoices.IsRisky(LowCutGroup.Exciters, cut, null));
        Assert.False(LowCutChoices.IsRisky(LowCutGroup.Backbox, cut, null));
    }

    [Fact]
    public void ProtectiveOrder_IsSafestFirst_AndHoldsEveryCabinetChoice()
    {
        Assert.Equal(new int?[] { 150, 120, null, 90, 60, 50, 40, 0 }, LowCutChoices.ProtectiveOrder);
        Assert.Equal(LowCutChoices.CabinetChoices.Order(), LowCutChoices.ProtectiveOrder.Order());
    }

    [Theory]
    // limit 90 Hz: everything more open than 90 is risky
    [InlineData(90, 150, false)]
    [InlineData(90, 120, false)]
    [InlineData(90, null, false)]
    [InlineData(90, 90, false)]
    [InlineData(90, 60, true)]
    [InlineData(90, 50, true)]
    [InlineData(90, 40, true)]
    [InlineData(90, 0, true)]
    // limit Off: nothing is risky
    [InlineData(0, 150, false)]
    [InlineData(0, 120, false)]
    [InlineData(0, null, false)]
    [InlineData(0, 90, false)]
    [InlineData(0, 60, false)]
    [InlineData(0, 50, false)]
    [InlineData(0, 40, false)]
    [InlineData(0, 0, false)]
    // limit 150 Hz: everything except 150 is risky
    [InlineData(150, 150, false)]
    [InlineData(150, 120, true)]
    [InlineData(150, null, true)]
    [InlineData(150, 90, true)]
    [InlineData(150, 60, true)]
    [InlineData(150, 50, true)]
    [InlineData(150, 40, true)]
    [InlineData(150, 0, true)]
    // limit two 90 Hz cuts: one 90 Hz cut and below are risky
    [InlineData(null, 150, false)]
    [InlineData(null, 120, false)]
    [InlineData(null, null, false)]
    [InlineData(null, 90, true)]
    [InlineData(null, 60, true)]
    [InlineData(null, 50, true)]
    [InlineData(null, 40, true)]
    [InlineData(null, 0, true)]
    public void IsRisky_WithLimit_MoreOpenThanTheLimitIsRisky(int? limit, int? cut, bool risky)
    {
        Assert.Equal(risky, LowCutChoices.IsRisky(LowCutGroup.Exciters, cut, Limit(limit)));
    }

    [Fact]
    public void IsRisky_WithLimit_BackboxIsNeverRisky()
    {
        Assert.False(LowCutChoices.IsRisky(LowCutGroup.Backbox, 0, Limit(150)));
    }

    [Fact]
    public void IsRisky_WithLimit_ACutThatIsNoChoice_FallsBackToTodaysRule()
    {
        Assert.True(LowCutChoices.IsRisky(LowCutGroup.Exciters, 45, Limit(0)));
        Assert.False(LowCutChoices.IsRisky(LowCutGroup.Exciters, 70, Limit(150)));
    }

    [Fact]
    public void IsRisky_PresetOverload_UsesTheTablesOwnCutElseThePresets()
    {
        var preset60 = new Preset("P", ExciterCut: 60);

        Assert.True(LowCutChoices.IsRisky(preset60, LowCutGroup.Exciters, null, Limit(90)));   // the preset's 60 Hz
        Assert.False(LowCutChoices.IsRisky(preset60, LowCutGroup.Exciters, 120, Limit(90)));   // the table's own cut wins
        Assert.True(LowCutChoices.IsRisky(new Preset("P"), LowCutGroup.Exciters, 60, Limit(90)));
        Assert.False(LowCutChoices.IsRisky(preset60, LowCutGroup.Exciters, null, Limit(60)));
        Assert.False(LowCutChoices.IsRisky(preset60, LowCutGroup.Backbox, 0, Limit(150)));
    }
}
