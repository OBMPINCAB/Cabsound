using CabSound.Core;
using Xunit;

namespace CabSound.Core.Tests;

public class OverlayMenuTests
{
    private static readonly TableLevel Start = new("VP.Fish Tales", 50, 71, -10, 10, 10, SubDb: 0);

    private static OverlayMenu Open() => new(Start, nightMode: false, ssfLimitDb: 10, nowMs: 0);

    [Fact]
    public void Opens_OnTableVolume()
    {
        Assert.Equal(MenuItem.Table, Open().Selected);
    }

    [Fact]
    public void Flippers_MoveAndWrapAround()
    {
        var m = Open();

        m.Handle(MenuCommand.Down, 10);
        Assert.Equal(MenuItem.Backglass, m.Selected);

        m.Handle(MenuCommand.Up, 20);
        m.Handle(MenuCommand.Up, 30);
        Assert.Equal(MenuItem.NightMode, m.Selected);
    }

    [Fact]
    public void MagnaSaves_ChangeSelectedItemLive()
    {
        var m = Open();

        m.Handle(MenuCommand.Increase, 10);
        Assert.Equal(52, m.Level.Volume);

        m.Handle(MenuCommand.Down, 20);       // Backbox
        m.Handle(MenuCommand.Decrease, 30);
        Assert.Equal(-10, m.Level.BackglassDb); // already at limit

        m.Handle(MenuCommand.Down, 40);       // Front
        m.Handle(MenuCommand.Decrease, 50);
        Assert.Equal(9, m.Level.FrontDb);
    }

    [Fact]
    public void Rear_And_Sub_AreAdjustable()
    {
        var m = Open();
        m.Handle(MenuCommand.Down, 1); m.Handle(MenuCommand.Down, 2); m.Handle(MenuCommand.Down, 3); // Rear
        m.Handle(MenuCommand.Decrease, 4);
        m.Handle(MenuCommand.Down, 5);                                                               // Sub
        m.Handle(MenuCommand.Increase, 6);

        Assert.Equal(9, m.Level.RearDb);
        Assert.Equal(1, m.Level.SubDb);
    }

    [Fact]
    public void NightMode_TogglesWithEitherMagna()
    {
        var m = Open();
        m.Handle(MenuCommand.Up, 1); // wrap to Night mode

        m.Handle(MenuCommand.Increase, 2);
        Assert.True(m.NightMode);
        m.Handle(MenuCommand.Decrease, 3);
        Assert.False(m.NightMode);
    }

    [Fact]
    public void Start_SavesAndCloses()
    {
        var m = Open();
        m.Handle(MenuCommand.Increase, 10);

        m.Handle(MenuCommand.Save, 20);

        Assert.Equal(MenuState.Saved, m.State);
        Assert.Equal(52, m.Level.Volume);
    }

    [Fact]
    public void Cancel_RestoresOriginal()
    {
        var m = Open();
        m.Handle(MenuCommand.Increase, 10);

        m.Handle(MenuCommand.Cancel, 20);

        Assert.Equal(MenuState.Cancelled, m.State);
        Assert.Equal(Start, m.Level);
    }

    [Fact]
    public void NoInputFor15Seconds_CancelsAndRestores()
    {
        var m = Open();
        m.Handle(MenuCommand.Increase, 1000);

        m.Tick(15_999);
        Assert.Equal(MenuState.Open, m.State);

        m.Tick(16_000);
        Assert.Equal(MenuState.Cancelled, m.State);
        Assert.Equal(Start, m.Level);
    }

    [Fact]
    public void AfterClosing_InputIsIgnored()
    {
        var m = Open();
        m.Handle(MenuCommand.Save, 10);

        m.Handle(MenuCommand.Increase, 20);

        Assert.Equal(50, m.Level.Volume);
    }
}
