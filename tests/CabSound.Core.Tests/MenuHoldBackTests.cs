using CabSound.Core;
using Xunit;

namespace CabSound.Core.Tests;

public class MenuHoldBackTests
{
    private const int LFlip = 0xA0, LMagna = 0xA2, Start = 0x78, Esc = 0x1B;

    private static MenuHoldBack Make() =>
        new(new MenuKeys(LFlip, 0xA1, LMagna, 0xA3, Start, 0x50));

    [Fact]
    public void Inactive_PassesAll()
    {
        var h = Make();

        Assert.False(h.Decide(LFlip, true));
        Assert.False(h.Decide(LFlip, false));
        Assert.False(h.Decide(Start, true));
        Assert.False(h.Decide(Start, false));
    }

    [Fact]
    public void Active_HoldsMenuKeyDownAndUp()
    {
        var h = Make();
        h.SetActive(true);

        Assert.True(h.Decide(LFlip, true));
        Assert.True(h.Decide(LFlip, true)); // auto-repeat while held
        Assert.True(h.Decide(LFlip, false));
    }

    [Fact]
    public void Active_PassesOtherKeys()
    {
        var h = Make();
        h.SetActive(true);

        Assert.False(h.Decide(Esc, true));
        Assert.False(h.Decide(Esc, false));
    }

    [Fact]
    public void KeyDownBeforeOpen_RepeatsAndUpPass()
    {
        var h = Make();
        h.Decide(LMagna, true);
        h.SetActive(true);

        Assert.False(h.Decide(LMagna, true));
        Assert.False(h.Decide(LMagna, false));
    }

    [Fact]
    public void HeldKey_UpAfterClose_StillHeldBack()
    {
        var h = Make();
        h.SetActive(true);
        Assert.True(h.Decide(Start, true));

        h.SetActive(false);

        Assert.True(h.Decide(Start, false));
        Assert.False(h.Decide(Start, true));
    }
}
