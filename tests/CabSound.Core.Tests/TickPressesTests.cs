using CabSound.Core;
using Xunit;

namespace CabSound.Core.Tests;

public class TickPressesTests
{
    const int LFlip = 0xA0, RFlip = 0xA1, LMagna = 0xA2, RMagna = 0xA3, Start = 0x31, Pause = 0x50;
    static TickPresses New() => new(new MenuKeys(LFlip, RFlip, LMagna, RMagna, Start, Pause));

    [Theory]
    [InlineData(LFlip, Speaker.FrontLeft)]
    [InlineData(LMagna, Speaker.FrontLeft)]
    [InlineData(RFlip, Speaker.FrontRight)]
    [InlineData(RMagna, Speaker.FrontRight)]
    public void Down_TicksItsSide(int vk, Speaker expected) => Assert.Equal(expected, New().Key(vk, true, true));

    [Fact]
    public void Up_NeverTicks()
    {
        var t = New();
        t.Key(LFlip, true, true);
        Assert.Null(t.Key(LFlip, false, true));
    }

    [Fact]
    public void AutoRepeat_TicksOnce()
    {
        var t = New();
        Assert.Equal(Speaker.FrontLeft, t.Key(LFlip, true, true));
        Assert.Null(t.Key(LFlip, true, true));
        Assert.Null(t.Key(LFlip, true, true));
        t.Key(LFlip, false, true);
        Assert.Equal(Speaker.FrontLeft, t.Key(LFlip, true, true));
    }

    [Fact]
    public void Inactive_NoTick() => Assert.Null(New().Key(RFlip, true, false));

    [Fact]
    public void HeldWhileInactive_NoTickWhenActiveAgain()
    {
        var t = New();
        Assert.Null(t.Key(LFlip, true, false)); // pressed while CabSound's menu was open
        Assert.Null(t.Key(LFlip, true, true));  // menu closed, key still auto-repeating
        t.Key(LFlip, false, true);
        Assert.Equal(Speaker.FrontLeft, t.Key(LFlip, true, true));
    }

    [Theory]
    [InlineData(Start)]
    [InlineData('A')]
    public void OtherKeys_NoTick(int vk) => Assert.Null(New().Key(vk, true, true));
}
