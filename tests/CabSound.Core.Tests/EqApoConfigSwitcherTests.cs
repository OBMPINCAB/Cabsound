using CabSound.Core;
using Xunit;

namespace CabSound.Core.Tests;

public class EqApoConfigSwitcherTests
{
    private const string RealConfig =
        "# Headroom for boosts - applies to all channels\r\nChannel: all\r\nPreamp: -5 dB\r\n\r\n" +
        "Channel: SUB\r\nFilter: ON LP Fc 90 Hz\r\n\r\nChannel: all\r\n\r\nInclude: PinVolSSF.txt\r\nDevice: all\r\n";

    [Fact]
    public void UseCabSound_SwapsIncludeAndTurnsOffFixedHeadroom()
    {
        // CabSound's include file does the headroom itself, so the fixed -5 dB would only make it quieter
        var result = EqApoConfigSwitcher.UseCabSound(RealConfig);

        Assert.Equal(RealConfig
            .Replace("Include: PinVolSSF.txt", "Include: CabSoundSSF.txt")
            .Replace("Preamp: -5 dB", "# Off while CabSound is active: Preamp: -5 dB"), result);
    }

    [Fact]
    public void UseCabSound_LeavesPreampsOnSpecificChannelsAlone()
    {
        var config = "Channel: SUB\r\nPreamp: 3 dB\r\nChannel: all\r\nPreamp: -5 dB\r\nInclude: PinVolSSF.txt\r\n";

        var result = EqApoConfigSwitcher.UseCabSound(config);

        Assert.Contains("Channel: SUB\r\nPreamp: 3 dB\r\n", result);
        Assert.Contains("# Off while CabSound is active: Preamp: -5 dB\r\n", result);
    }

    [Fact]
    public void UsePinVol_SwapsBackExactly_IncludingTheHeadroom()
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

    // The level file names logical channels (SL SR = front exciters), so a Side/Rear jack swap must come after it
    private const string Swap = "Copy: L_TMP=SL R_TMP=SR SL=RL SR=RR RL=L_TMP RR=R_TMP";
    private const string SwapAbove = "Channel: all\r\nPreamp: -2 dB\r\n" + Swap +
        "\r\nChannel: SL SR RL RR\r\nFilter: ON HP Fc 90 Hz\r\nChannel: all\r\nInclude: PinVolSSF.txt";

    [Fact]
    public void UseCabSound_MovesAJackSwapFromAboveTheIncludeToBelowIt()
    {
        var result = EqApoConfigSwitcher.UseCabSound(SwapAbove);

        var active = result.Split("\r\n").Where(l => !l.StartsWith('#')).ToList();
        Assert.Single(active, l => l == Swap);
        Assert.True(active.IndexOf(Swap) > active.IndexOf("Include: CabSoundSSF.txt"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("\r\n")]
    public void UsePinVol_PutsAMovedJackSwapBackExactly(string ending)
    {
        var cab = EqApoConfigSwitcher.UseCabSound(SwapAbove + ending);

        Assert.Equal(SwapAbove + ending, EqApoConfigSwitcher.UsePinVol(cab));
        Assert.Equal(cab, EqApoConfigSwitcher.UseCabSound(cab));
    }

    [Fact]
    public void UseCabSound_LeavesAJackSwapBelowTheIncludeAndOtherCopyLinesAlone()
    {
        var config = "Copy: SUB=0.5*L+0.5*R\r\nInclude: PinVolSSF.txt\r\nCopy: SL=RL SR=RR RL=SL RR=SR\r\n";

        Assert.Equal(config.Replace("PinVolSSF", "CabSoundSSF"), EqApoConfigSwitcher.UseCabSound(config));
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
