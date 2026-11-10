using CabSound.Core;
using Xunit;

namespace CabSound.Core.Tests;

public class ControlLayoutsTests
{
    private static readonly InputId VolUp = InputId.Joy(20), VolDown = InputId.Joy(21);
    private static readonly InputId BgUp = InputId.Joy(19), BgDown = InputId.Joy(16);
    private static readonly InputId FrontUp = InputId.Joy(17), FrontDown = InputId.Joy(18);

    private static List<CabAction> Press(GestureDetector d, InputId b)
    {
        var fired = new List<CabAction>(d.Down(b, 0));
        fired.AddRange(d.Up(b, 100));
        return fired;
    }

    private static List<CabAction> Hold(GestureDetector d, InputId b, long ms)
    {
        var fired = new List<CabAction>(d.Down(b, 0));
        for (long t = 0; t <= ms; t += 50) fired.AddRange(d.Tick(t));
        fired.AddRange(d.Up(b, ms + 10));
        return fired;
    }

    [Fact]
    public void PinVolLayout_KeepsEveryButtonsJob()
    {
        var d = new GestureDetector(ControlLayouts.PinVolStyle(), 2000);

        Assert.Equal(new[] { CabAction.TableUp }, Press(d, VolUp));
        Assert.Equal(new[] { CabAction.TableDown }, Press(d, VolDown));
        Assert.Equal(new[] { CabAction.BackglassUp }, Press(d, BgUp));
        Assert.Equal(new[] { CabAction.BackglassDown }, Press(d, BgDown));
        Assert.Equal(new[] { CabAction.FrontUp }, Press(d, FrontUp));
        Assert.Equal(new[] { CabAction.FrontDown }, Press(d, FrontDown));
    }

    [Fact]
    public void SimpleLayout_UsesSelectedGroupAndCycleButton()
    {
        var d = new GestureDetector(ControlLayouts.Simple(), 2000);

        Assert.Equal(new[] { CabAction.AdjustUp }, Press(d, VolUp));
        Assert.Equal(new[] { CabAction.AdjustDown }, Press(d, VolDown));
        Assert.Equal(new[] { CabAction.NextGroup }, Press(d, BgUp));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void BothLayouts_HoldVolUpOneSecond_OpensMenu(bool pinVolStyle)
    {
        var d = new GestureDetector(pinVolStyle ? ControlLayouts.PinVolStyle() : ControlLayouts.Simple(), 2000);

        Assert.Equal(new[] { CabAction.OpenMenu }, Hold(d, VolUp, 1000));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void BothLayouts_HoldVolDownTwoSeconds_TogglesNightMode(bool pinVolStyle)
    {
        var d = new GestureDetector(pinVolStyle ? ControlLayouts.PinVolStyle() : ControlLayouts.Simple(), 2000);

        Assert.Equal(new[] { CabAction.NightMode }, Hold(d, VolDown, 2000));
    }

    [Fact]
    public void PressOnly_VolumeUpActsOnPress()
    {
        var layout = ControlLayouts.PinVolStylePressOnly();
        var d = new GestureDetector(layout, 2000);

        Assert.Equal([CabAction.TableUp], d.Down(VolUp, 0));
        Assert.Equal([CabAction.TableDown], d.Down(VolDown, 0));
        Assert.DoesNotContain(layout, b => b.Hold);
    }

    [Fact]
    public void HoldVolDownOneSecond_IsNotNightModeYet()
    {
        var d = new GestureDetector(ControlLayouts.PinVolStyle(), 2000);

        Assert.Equal(new[] { CabAction.TableDown }, Hold(d, VolDown, 1000));
    }
}
