namespace CabSound.Core;

public enum MenuCommand { Up, Down, Decrease, Increase, Close }
public enum MenuPage { Main, Display, Save }
public enum MenuRow
{
    TableVolume, Preset, Backbox, FrontExciters, RearExciters, BackboxLowCut, ExciterLowCut, GlobalVolume, NightMode, Save, Display,
    Window, Rotation, Position, NudgeAlong, NudgeToward, Size, Opacity, Monitor, Back,
    // Save page: each needs two presses
    BackToPreset, SaveToPreset, AllOnPreset, Reset,
}

/// <summary>A change the menu asks for: this row, one step down (-1) or up (+1), for this window.</summary>
public sealed record MenuEffect(MenuRow Row, int Direction, OverlayKind Window);

/// <summary>
/// The on-screen menu's navigation only: pages, selected row, two-press confirm, idle close.
/// Main page: the running table's values. Save page: "Back to preset", "Save to preset", "All tables on preset"
/// and "Reset table", each asked twice. Display page: where the pop-up and the menu sit.
/// Levels live in the engine, which applies the returned effects.
/// </summary>
public sealed class OverlayMenu(long nowMs)
{
    public const int IdleTimeoutMs = 15_000;
    public const int ResetConfirmMs = 3_000;

    private static readonly MenuRow[] MainRows = [.. Enum.GetValues<MenuRow>().TakeWhile(r => r != MenuRow.Window)];
    private static readonly MenuRow[] DisplayRows = [.. Enum.GetValues<MenuRow>().SkipWhile(r => r != MenuRow.Window).TakeWhile(r => r != MenuRow.BackToPreset)];
    private static readonly MenuRow[] SaveRows = [MenuRow.BackToPreset, MenuRow.SaveToPreset, MenuRow.AllOnPreset, MenuRow.Reset, MenuRow.Back];

    private long _lastInputMs = nowMs;
    private long _armedAtMs;

    public MenuPage Page { get; private set; } = MenuPage.Main;
    public MenuRow Selected { get; private set; } = MenuRow.TableVolume;
    public OverlayKind EditingWindow { get; private set; } = OverlayKind.Popup;
    /// <summary>The Save-page row pressed once and waiting for its second press; null = none.</summary>
    public MenuRow? Armed { get; private set; }

    public bool ResetArmed => Armed == MenuRow.Reset;
    public bool IsClosed { get; private set; }

    public static IReadOnlyList<MenuRow> Rows(MenuPage page) => page switch
    {
        MenuPage.Main => MainRows,
        MenuPage.Save => SaveRows,
        _ => DisplayRows,
    };

    public MenuEffect? Handle(MenuCommand command, long nowMs)
    {
        Tick(nowMs);
        if (IsClosed) return null;
        _lastInputMs = nowMs;

        switch (command)
        {
            case MenuCommand.Close: IsClosed = true; return null;
            case MenuCommand.Up: Move(-1); return null;
            case MenuCommand.Down: Move(+1); return null;
        }

        if (Armed != Selected) Armed = null;

        switch (Selected)
        {
            case MenuRow.Display: Go(MenuPage.Display, MenuRow.Window); return null;
            case MenuRow.Save: Go(MenuPage.Save, MenuRow.BackToPreset); return null;
            case MenuRow.Back: Go(MenuPage.Main, Page == MenuPage.Save ? MenuRow.Save : MenuRow.Display); return null;
            case MenuRow.Window:
                EditingWindow = EditingWindow == OverlayKind.Popup ? OverlayKind.Menu : OverlayKind.Popup;
                return null;
            case MenuRow.BackToPreset or MenuRow.SaveToPreset or MenuRow.AllOnPreset or MenuRow.Reset:
                if (Armed != Selected) { Armed = Selected; _armedAtMs = nowMs; return null; }
                Armed = null;
                return new MenuEffect(Selected, +1, EditingWindow);
            default:
                return new MenuEffect(Selected, command == MenuCommand.Increase ? +1 : -1, EditingWindow);
        }
    }

    public void Tick(long nowMs)
    {
        if (IsClosed) return;
        if (nowMs - _lastInputMs >= IdleTimeoutMs) IsClosed = true;
        if (Armed is not null && nowMs - _armedAtMs > ResetConfirmMs) Armed = null;
    }

    private void Move(int step)
    {
        Armed = null;
        var rows = Rows(Page);
        var index = ((IList<MenuRow>)rows).IndexOf(Selected);
        Selected = rows[(index + step + rows.Count) % rows.Count];
    }

    private void Go(MenuPage page, MenuRow selected)
    {
        Page = page;
        Selected = selected;
    }
}
