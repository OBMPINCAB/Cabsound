using CabSound.Core;
using Xunit;

namespace CabSound.Core.Tests;

public class SoundSettingsTests
{
    [Fact]
    public void Step_WalksTheListAndStopsAtTheEnds()
    {
        Assert.Equal(0, LowCutChoices.Step(null, +1));
        Assert.Equal(40, LowCutChoices.Step(0, +1));
        Assert.Equal(120, LowCutChoices.Step(120, +1));
        Assert.Null(LowCutChoices.Step(0, -1));
        Assert.Null(LowCutChoices.Step(null, -1));
        Assert.Equal(60, LowCutChoices.Step(55, +1)); // a value not in the list moves to the nearest one in that direction
        Assert.Equal(40, LowCutChoices.Step(55, -1));
    }

    [Theory]
    [InlineData(null, "Preset's cut")]
    [InlineData(0, "Off")]
    [InlineData(90, "90 Hz")]
    public void Label_IsPlainWords(int? value, string expected) => Assert.Equal(expected, LowCutChoices.Label(value));

    [Fact]
    public void IsRisky_OnlyExcitersOffOrUnder60()
    {
        Assert.True(LowCutChoices.IsRisky(LowCutGroup.Exciters, 0, null));
        Assert.True(LowCutChoices.IsRisky(LowCutGroup.Exciters, 40, null));
        Assert.False(LowCutChoices.IsRisky(LowCutGroup.Exciters, 60, null));
        Assert.False(LowCutChoices.IsRisky(LowCutGroup.Exciters, null, null));
        Assert.False(LowCutChoices.IsRisky(LowCutGroup.Backbox, 0, null));
    }

    [Fact]
    public void Defaults_AreOriginal_DipOn_NotSwapped()
    {
        Assert.Equal(new SoundSettings(LowCutMode.Original, true, false, false), new SoundSettings());
    }
}
