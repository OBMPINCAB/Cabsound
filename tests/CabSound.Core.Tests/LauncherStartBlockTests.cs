using CabSound.Core;
using Xunit;

namespace CabSound.Core.Tests;

/// <summary>Start does nothing in VPX 10.9's own launcher (there it would open 10.9's menu); in a table it passes.</summary>
public class LauncherStartBlockTests
{
    private const int One = 0x31, F9 = 0x78, LFlip = 0xA0, Enter = 0x0D;

    private bool _launcher = true;

    private LauncherStartBlock Make() => new([One, F9], () => _launcher);

    [Fact]
    public void InLauncher_HoldsBackStartDownAndUp()
    {
        var b = Make();
        Assert.True(b.Decide(F9, true));
        Assert.True(b.Decide(F9, false));
        Assert.True(b.Decide(One, true));
        Assert.True(b.Decide(One, false));
    }

    [Fact]
    public void InTable_PassesStart()
    {
        _launcher = false;
        var b = Make();
        Assert.False(b.Decide(F9, true));
        Assert.False(b.Decide(F9, false));
    }

    [Fact]
    public void OtherKeys_AlwaysPass()
    {
        var b = Make();
        Assert.False(b.Decide(LFlip, true));
        Assert.False(b.Decide(LFlip, false));
        Assert.False(b.Decide(Enter, true));
        Assert.False(b.Decide(Enter, false));
    }

    // Each press stays whole: whoever got the down gets the up, even if the launcher opens or closes in between.
    [Fact]
    public void PressStartedInLauncher_UpHeldBackAfterTableStarts()
    {
        var b = Make();
        Assert.True(b.Decide(F9, true));
        _launcher = false;
        Assert.True(b.Decide(F9, false));
    }

    [Fact]
    public void PressStartedInTable_UpPassesAfterLauncherReturns()
    {
        _launcher = false;
        var b = Make();
        Assert.False(b.Decide(F9, true));
        _launcher = true;
        Assert.False(b.Decide(F9, false));
    }

    [Fact]
    public void AutoRepeat_KeepsTheFirstDecision()
    {
        var b = Make();
        Assert.True(b.Decide(F9, true));
        _launcher = false;
        Assert.True(b.Decide(F9, true));
        Assert.True(b.Decide(F9, false));
    }

    // A lost up doesn't stick: Windows only auto-repeats the key pressed last, so after another key a "down" is a new press.
    [Fact]
    public void LostUp_NextPressDecidedAfresh()
    {
        var b = Make();
        Assert.True(b.Decide(F9, true)); // its up never comes
        b.Decide(LFlip, true);
        b.Decide(LFlip, false);
        _launcher = false;
        Assert.False(b.Decide(F9, true));
        Assert.False(b.Decide(F9, false));
    }

    [Fact]
    public void NoStartKeys_PassesEverything()
    {
        var b = new LauncherStartBlock([], () => true);
        Assert.False(b.Decide(F9, true));
        Assert.False(b.Decide(F9, false));
    }

    // 10.9 can have several keys for Start ("Key;30 | Key;66"): all of them count.
    [Fact]
    public void StartKeys_AllOf109sStartKeys()
    {
        const string ini = """
            [Input]
            Mapping.Start = Key;30 | Key;66
            Mapping.LaunchBall = Key;40
            Mapping.GenTournament = Key;226 & Key;30
            """;
        Assert.Equal([One, F9], LauncherStartBlock.StartKeys(Vpx109Input.Read(ini)).Order());
    }

    // Only 10.9 without a table is its launcher; 10.8 without a table is its editor.
    [Theory]
    [InlineData("Visual Pinball", true, true)]
    [InlineData("Visual Pinball", false, false)]
    [InlineData("VP.Fish Tales (Williams 1992) VPW 1.1", true, false)]
    [InlineData("PinUP Popper", true, false)]
    [InlineData("System", false, false)]
    public void IsLauncher(string tableKey, bool is109, bool expected) =>
        Assert.Equal(expected, LauncherStartBlock.IsLauncher(tableKey, is109));
}
