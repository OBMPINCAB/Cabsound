using CabSound.Core;
using Xunit;

namespace CabSound.Core.Tests;

public class MenuSessionTests
{
    private const int LShift = 0xA0, LCtrl = 0xA2, RCtrl = 0xA3, F9 = 0x78, VolUp = 0xAF;

    private static MenuSession New() =>
        new(new MenuKeys(LShift, 0xA1, LCtrl, RCtrl, F9, 0x50));

    private static readonly MenuSignal Pause = new(MenuSignalKind.TapPause);
    private static readonly MenuSignal CloseSignal = new(MenuSignalKind.Close);
    private static MenuSignal Cmd(MenuCommand c) => new(MenuSignalKind.Command, c);

    [Fact]
    public void NotOpen_NoSignals()
    {
        var s = New();

        Assert.Empty(s.Key(LShift, true, 0));
        Assert.Empty(s.Key(F9, true, 10));
        Assert.Empty(s.Tick(1000));
        Assert.False(s.IsOpen);
    }

    [Fact]
    public void Open_CtrlDown_PausesOnCtrlUp()
    {
        var s = New();
        s.Key(LCtrl, true, 0);

        Assert.Empty(s.Open(true, 10));
        Assert.True(s.IsOpen);
        Assert.Equal([Pause], s.Key(LCtrl, false, 50));
    }

    [Fact]
    public void Open_NoCtrl_PausesAtOnce()
    {
        var s = New();

        Assert.Equal([Pause], s.Open(true, 0));
    }

    [Fact]
    public void Open_NoPause_ForNonVpx()
    {
        var s = New();

        Assert.Empty(s.Open(false, 0));
        Assert.Equal([CloseSignal], s.Key(F9, true, 10));
    }

    [Fact]
    public void Flipper_GivesCommand_AndRepeats()
    {
        var s = New();
        s.Open(false, 0);

        Assert.Equal([Cmd(MenuCommand.Up)], s.Key(LShift, true, 0));
        Assert.Empty(s.Tick(300));
        Assert.Equal([Cmd(MenuCommand.Up)], s.Tick(400));
        Assert.Equal([Cmd(MenuCommand.Up)], s.Tick(500));
        s.Key(LShift, false, 510);
        Assert.Empty(s.Tick(700));
    }

    [Fact]
    public void RepeatOfOpeningKeys_IsIgnored()
    {
        var s = New();
        s.Key(LCtrl, true, 0);
        s.Key(VolUp, true, 0);
        s.Open(false, 10);

        Assert.Empty(s.Key(LCtrl, true, 500));
        Assert.Empty(s.Key(VolUp, true, 500));
        Assert.Empty(s.Tick(2000));
        s.Key(LCtrl, false, 600);
        s.Key(VolUp, false, 600);

        Assert.Equal([CloseSignal], s.Key(VolUp, true, 700));
    }

    [Fact]
    public void Start_Closes_AndResumes()
    {
        var s = New();
        s.Open(true, 0);

        Assert.Equal([CloseSignal, Pause], s.Key(F9, true, 100));
        Assert.False(s.IsOpen);
    }

    [Fact]
    public void Close_WithoutPause_WhenTableGone()
    {
        var s = New();
        s.Open(true, 0);

        Assert.Empty(s.Close(tableStillRunning: false));
        Assert.False(s.IsOpen);
    }

    [Fact]
    public void Close_BeforePauseSent_DropsPause()
    {
        var s = New();
        s.Key(LCtrl, true, 0);
        s.Open(true, 10);

        Assert.Empty(s.Close());
        Assert.Empty(s.Key(LCtrl, false, 50));
    }

    [Fact]
    public void Close_WhenPauseWasSent_Resumes()
    {
        var s = New();
        s.Open(true, 0);

        Assert.Equal([Pause], s.Close());
    }

    [Fact]
    public void Close_WhenAlreadyClosed_IsEmpty()
    {
        Assert.Empty(New().Close());
    }

    [Fact]
    public void Close_StopsRepeats()
    {
        var s = New();
        s.Open(false, 0);
        s.Key(LShift, true, 0);
        s.Close();

        Assert.Empty(s.Tick(1000));
    }

    // --- Missed key-ups (owner 2026-11-11: the menu sometimes scrolled by itself) ---
    // Both flippers are Shift keys; Windows can drop the key-up of one Shift while the other is down.

    private const int RShift = 0xA1;

    private static MenuSession Opened()
    {
        var s = New();
        s.Open(pauseTable: false, 0);
        return s;
    }

    [Fact]
    public void MissedKeyUp_OfTheFirstFlipper_DoesNotScrollForever()
    {
        var s = Opened();
        s.Key(LShift, true, 0);
        s.Key(RShift, true, 100);
        // LShift released here, but its key-up never arrives
        s.Key(RShift, false, 200);

        Assert.Empty(s.Tick(5000));
    }

    [Fact]
    public void MissedKeyUp_OfTheSecondFlipper_StopsWhenTheOtherIsReleased()
    {
        var s = Opened();
        s.Key(LShift, true, 0);
        s.Key(RShift, true, 100);
        // RShift released here, but its key-up never arrives
        s.Key(LShift, false, 200);

        Assert.Empty(s.Tick(5000));
    }

    [Fact]
    public void OnlyTheLatestPressRepeats()
    {
        var s = Opened();
        s.Key(LShift, true, 0);
        s.Key(RShift, true, 100);

        Assert.Equal([Cmd(MenuCommand.Down)], s.Tick(1000));
    }

    [Fact]
    public void PressAfterAMissedKeyUp_StillCounts()
    {
        var s = Opened();
        s.Key(LShift, true, 0);
        s.Key(RShift, true, 100);
        s.Key(RShift, false, 200); // LShift's key-up was lost

        Assert.Equal([Cmd(MenuCommand.Up)], s.Key(LShift, true, 300));
    }

    [Fact]
    public void WindowsKeyRepeat_OfAHeldKey_IsStillIgnored()
    {
        var s = Opened();
        s.Key(LShift, true, 0);

        Assert.Empty(s.Key(LShift, true, 500));
        Assert.Empty(s.Key(LShift, true, 530));
    }
}
