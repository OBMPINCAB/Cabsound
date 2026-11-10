using CabSound.Core;
using Xunit;

namespace CabSound.Core.Tests;

public class EqApoConfigSwitcherTests
{
    private const string RealConfig =
        "# Headroom for boosts - applies to all channels\r\nChannel: all\r\nPreamp: -5 dB\r\n\r\n" +
        "Channel: SUB\r\nFilter: ON LP Fc 90 Hz\r\n\r\nChannel: all\r\n\r\nInclude: PinVolSSF.txt\r\nDevice: all\r\n";

    [Fact]
    public void UseCabSound_SwapsOnlyTheIncludeLine()
    {
        var result = EqApoConfigSwitcher.UseCabSound(RealConfig);

        Assert.Equal(RealConfig.Replace("Include: PinVolSSF.txt", "Include: CabSoundSSF.txt"), result);
    }

    [Fact]
    public void UsePinVol_SwapsBack()
    {
        var cab = EqApoConfigSwitcher.UseCabSound(RealConfig);

        Assert.Equal(RealConfig, EqApoConfigSwitcher.UsePinVol(cab));
    }

    [Fact]
    public void UseCabSound_IsSafeToRunTwice()
    {
        var once = EqApoConfigSwitcher.UseCabSound(RealConfig);

        Assert.Equal(once, EqApoConfigSwitcher.UseCabSound(once));
    }

    [Fact]
    public void UseCabSound_AddsIncludeAtEndWhenMissing()
    {
        var result = EqApoConfigSwitcher.UseCabSound("Channel: all\r\nPreamp: -5 dB\r\n");

        Assert.EndsWith("Channel: all\r\nInclude: CabSoundSSF.txt\r\n", result);
    }

    [Theory]
    [InlineData("Include: PinVolSSF.txt", "PinVol")]
    [InlineData("Include: CabSoundSSF.txt", "CabSound")]
    [InlineData("Preamp: -5 dB", "None")]
    public void ActiveOwner_ReportsWhoControlsLevels(string config, string expected)
    {
        Assert.Equal(expected, EqApoConfigSwitcher.ActiveOwner(config));
    }
}
