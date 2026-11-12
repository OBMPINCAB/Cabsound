using CabSound.Core;
using Xunit;

namespace CabSound.Core.Tests;

public class OverlayMenuTests
{
    private static OverlayMenu Open() => new(nowMs: 0);

    private static OverlayMenu OnDisplayPage()
    {
        var m = Open();
        m.Handle(MenuCommand.Up, 1);        // wraps to Display
        m.Handle(MenuCommand.Increase, 2);  // opens Display page
        return m;
    }

    private static OverlayMenu OnSavePage()
    {
        var m = Open();
        long now = 1;
        Select(m, MenuRow.Save, ref now);
        m.Handle(MenuCommand.Increase, 0);
        return m;
    }

    private static void Select(OverlayMenu m, MenuRow row, ref long now)
    {
        while (m.Selected != row) m.Handle(MenuCommand.Down, now++);
    }

    [Fact]
    public void Opens_OnTableVolume_MainPage()
    {
        var m = Open();

        Assert.Equal(MenuPage.Main, m.Page);
        Assert.Equal(MenuRow.TableVolume, m.Selected);
        Assert.Equal(OverlayKind.Popup, m.EditingWindow);
        Assert.False(m.IsClosed);
    }

    [Fact]
    public void Rows_ListEachPageInOrder()
    {
        Assert.Equal(
            [MenuRow.TableVolume, MenuRow.Preset, MenuRow.Backbox, MenuRow.FrontExciters, MenuRow.RearExciters, MenuRow.BackboxLowCut, MenuRow.ExciterLowCut,
             MenuRow.GlobalVolume, MenuRow.NightMode, MenuRow.Save, MenuRow.Display],
            OverlayMenu.Rows(MenuPage.Main));
        Assert.Equal(
            [MenuRow.Window, MenuRow.Rotation, MenuRow.Position, MenuRow.NudgeAlong, MenuRow.NudgeToward,
             MenuRow.Size, MenuRow.Opacity, MenuRow.Monitor, MenuRow.Back],
            OverlayMenu.Rows(MenuPage.Display));
    }

    [Fact]
    public void Flippers_MoveAndWrap()
    {
        var m = Open();

        m.Handle(MenuCommand.Up, 1);
        Assert.Equal(MenuRow.Display, m.Selected);

        m.Handle(MenuCommand.Down, 2);
        Assert.Equal(MenuRow.TableVolume, m.Selected);

        m.Handle(MenuCommand.Down, 3);
        Assert.Equal(MenuRow.Preset, m.Selected);
    }

    [Fact]
    public void Rows_Main_HasPresetSecond_ElevenRows()
    {
        Assert.Equal(11, OverlayMenu.Rows(MenuPage.Main).Count);
        Assert.Equal(MenuRow.Preset, OverlayMenu.Rows(MenuPage.Main)[1]);
    }

    [Fact]
    public void Preset_IncreaseAndDecrease_GiveEffects()
    {
        var m = Open();
        m.Handle(MenuCommand.Down, 1);

        Assert.Equal(new MenuEffect(MenuRow.Preset, +1, OverlayKind.Popup), m.Handle(MenuCommand.Increase, 2));
        Assert.Equal(new MenuEffect(MenuRow.Preset, -1, OverlayKind.Popup), m.Handle(MenuCommand.Decrease, 3));
    }

    [Fact]
    public void Magnas_GiveEffects()
    {
        var m = Open();

        Assert.Equal(new MenuEffect(MenuRow.TableVolume, +1, OverlayKind.Popup), m.Handle(MenuCommand.Increase, 1));
        Assert.Equal(new MenuEffect(MenuRow.TableVolume, -1, OverlayKind.Popup), m.Handle(MenuCommand.Decrease, 2));
    }

    [Fact]
    public void DisplayRow_OpensDisplayPage_BackReturns()
    {
        var m = Open();
        m.Handle(MenuCommand.Up, 1);

        Assert.Null(m.Handle(MenuCommand.Decrease, 2));
        Assert.Equal(MenuPage.Display, m.Page);
        Assert.Equal(MenuRow.Window, m.Selected);

        m.Handle(MenuCommand.Up, 3);
        Assert.Equal(MenuRow.Back, m.Selected);
        Assert.Null(m.Handle(MenuCommand.Increase, 4));
        Assert.Equal(MenuPage.Main, m.Page);
        Assert.Equal(MenuRow.Display, m.Selected);
    }

    [Fact]
    public void WindowRow_TogglesEditingWindow_EffectsCarryIt()
    {
        var m = OnDisplayPage();
        long now = 10;

        Assert.Null(m.Handle(MenuCommand.Increase, now++));
        Assert.Equal(OverlayKind.Menu, m.EditingWindow);

        Select(m, MenuRow.Rotation, ref now);
        Assert.Equal(new MenuEffect(MenuRow.Rotation, +1, OverlayKind.Menu), m.Handle(MenuCommand.Increase, now++));

        Select(m, MenuRow.Window, ref now);
        m.Handle(MenuCommand.Decrease, now);
        Assert.Equal(OverlayKind.Popup, m.EditingWindow);
    }

    // --- Save page ---

    [Fact]
    public void Rows_SavePage_InOrder()
    {
        Assert.Equal(
            [MenuRow.BackToPreset, MenuRow.SaveToPreset, MenuRow.AllOnPreset, MenuRow.Reset, MenuRow.Back],
            OverlayMenu.Rows(MenuPage.Save));
    }

    [Fact]
    public void SaveRow_OpensSavePage_BackReturnsToTheSaveRow()
    {
        var m = Open();
        long now = 1;
        Select(m, MenuRow.Save, ref now);

        Assert.Null(m.Handle(MenuCommand.Increase, 100));
        Assert.Equal(MenuPage.Save, m.Page);
        Assert.Equal(MenuRow.BackToPreset, m.Selected);

        m.Handle(MenuCommand.Up, 101);
        Assert.Equal(MenuRow.Back, m.Selected);
        Assert.Null(m.Handle(MenuCommand.Decrease, 102));
        Assert.Equal(MenuPage.Main, m.Page);
        Assert.Equal(MenuRow.Save, m.Selected);
    }

    [Theory]
    [InlineData(MenuRow.BackToPreset)]
    [InlineData(MenuRow.SaveToPreset)]
    [InlineData(MenuRow.AllOnPreset)]
    [InlineData(MenuRow.Reset)]
    public void SavePageRows_NeedTwoPresses_Within3s(MenuRow row)
    {
        var m = OnSavePage();
        long now = 1;
        Select(m, row, ref now);

        Assert.Null(m.Handle(MenuCommand.Increase, 1000));
        Assert.Equal(row, m.Armed);
        Assert.Equal(new MenuEffect(row, +1, OverlayKind.Popup), m.Handle(MenuCommand.Decrease, 3000));
        Assert.Null(m.Armed);

        // Too late: the press only arms again
        Assert.Null(m.Handle(MenuCommand.Increase, 4000));
        Assert.Null(m.Handle(MenuCommand.Increase, 7001));
        Assert.Equal(row, m.Armed);
    }

    [Fact]
    public void ArmedRow_Disarms_OnMove_SoTheNextRowNeedsItsOwnTwoPresses()
    {
        var m = OnSavePage();   // on "Back to preset"

        m.Handle(MenuCommand.Increase, 1000);
        m.Handle(MenuCommand.Down, 1100);     // to "Save to preset"

        Assert.Null(m.Armed);
        Assert.Null(m.Handle(MenuCommand.Increase, 1200));
        Assert.Equal(MenuRow.SaveToPreset, m.Armed);
    }

    [Fact]
    public void ArmedRow_Disarms_WhenLeavingThePage()
    {
        var m = OnSavePage();
        m.Handle(MenuCommand.Increase, 1000);
        m.Handle(MenuCommand.Up, 1100);         // Back
        m.Handle(MenuCommand.Increase, 1200);   // main page

        Assert.Null(m.Armed);
        Assert.False(m.ResetArmed);
    }

    [Fact]
    public void Reset_NeedsTwoPresses_Within3s()
    {
        var m = OnSavePage();
        long now = 0;
        Select(m, MenuRow.Reset, ref now);

        Assert.Null(m.Handle(MenuCommand.Increase, 1000));
        Assert.True(m.ResetArmed);
        Assert.Equal(new MenuEffect(MenuRow.Reset, +1, OverlayKind.Popup), m.Handle(MenuCommand.Decrease, 3000));
        Assert.False(m.ResetArmed);
    }

    [Fact]
    public void Reset_Disarms_AfterMoveOrTimeout()
    {
        var m = OnSavePage();
        long now = 0;
        Select(m, MenuRow.Reset, ref now);

        m.Handle(MenuCommand.Increase, 1000);
        m.Handle(MenuCommand.Down, 1100);
        Assert.False(m.ResetArmed);

        m.Handle(MenuCommand.Up, 1200);
        m.Handle(MenuCommand.Increase, 1300);
        Assert.True(m.ResetArmed);
        m.Tick(4301);
        Assert.False(m.ResetArmed);

        m.Handle(MenuCommand.Increase, 4302);
        Assert.True(m.ResetArmed);
        // Pressing after more than 3 s only arms again; it does not reset.
        Assert.Null(m.Handle(MenuCommand.Increase, 7303));
        Assert.True(m.ResetArmed);
    }

    [Fact]
    public void Close_ClosesAndIgnoresLaterInput()
    {
        var m = Open();

        Assert.Null(m.Handle(MenuCommand.Close, 1));
        Assert.True(m.IsClosed);
        Assert.Null(m.Handle(MenuCommand.Increase, 2));
        Assert.Equal(MenuRow.TableVolume, m.Selected);
    }

    [Fact]
    public void Idle15s_Closes()
    {
        var m = Open();

        m.Tick(14_999);
        Assert.False(m.IsClosed);
        m.Tick(15_000);
        Assert.True(m.IsClosed);
    }

    [Fact]
    public void Input_RestartsIdleTimer_AndLateInputCloses()
    {
        var m = Open();
        m.Handle(MenuCommand.Down, 10_000);
        m.Tick(24_999);
        Assert.False(m.IsClosed);

        Assert.Null(m.Handle(MenuCommand.Increase, 40_000));
        Assert.True(m.IsClosed);
    }
}
