using CabSound.Core;
using Xunit;

namespace CabSound.Core.Tests;

public class PresetsTests
{
    [Fact]
    public void Defaults_AreSix_FirstIsDefault_AllWithTheGivenCuts()
    {
        var p = Presets.Defaults(null, 60);
        Assert.Equal(6, p.Count);
        Assert.Equal(new Preset("Default", 0, 0, 0, null, 60), p[0]);
        Assert.Equal(new Preset("Preset 2", 0, 0, 0, null, 60), p[1]);
        Assert.Equal("Preset 6", p[5].Name);
    }

    [Fact]
    public void Normalize_Null_GivesDefaults() => Assert.Equal(Presets.Defaults(40, 0), Presets.Normalize(null, 40, 0));

    [Fact]
    public void Normalize_TooFew_FillsUpWithCopiesOfTheFirst()
    {
        var p = Presets.Normalize([new Preset("Loud", 2, 1, 0, 90, 0)], null, null);
        Assert.Equal(6, p.Count);
        Assert.Equal(new Preset("Loud", 2, 1, 0, 90, 0), p[0]);
        Assert.Equal(new Preset("Preset 3", 2, 1, 0, 90, 0), p[2]);
    }

    [Fact]
    public void Normalize_Empty_GivesDefaults() => Assert.Equal(Presets.Defaults(40, 0), Presets.Normalize([], 40, 0));

    [Fact]
    public void Normalize_TooMany_KeepsTheFirstSix() =>
        Assert.Equal(6, Presets.Normalize(Enumerable.Range(0, 9).Select(i => new Preset($"P{i}")).ToList(), null, null).Count);

    [Theory]
    [InlineData(null, 0, "Default")]
    [InlineData("   ", 2, "Preset 3")]
    [InlineData("  Music tables ", 1, "Music tables")]
    [InlineData("A very long preset name that will not fit", 1, "A very long preset name")]
    public void Named_EmptyOrLong_IsMadeUsable(string? name, int index, string expected) =>
        Assert.Equal(expected, Presets.Named(name, index));

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(6, 0)]
    [InlineData(5, 5)]
    public void Index_OutsideTheSix_IsTheDefault(int saved, int expected) => Assert.Equal(expected, Presets.Index(saved));
}
