namespace CabSound.Core;

public enum MenuCommand { Up, Down, Decrease, Increase, Close }
public enum MenuPage { Main, Display }
public enum MenuRow
{
    TableVolume, Backbox, FrontExciters, RearExciters, BackboxLowCut, ExciterLowCut, GlobalVolume, NightMode, Reset, Display,
    Window, Rotation, Position, NudgeAlong, NudgeToward, Size, Opacity, Monitor, Back,
}

/// <summary>A change the menu asks for: this row, one step down (-1) or up (+1), for this window.</summary>
public sealed record MenuEffect(MenuRow Row, int Direction, OverlayKind Window);

/// <summary>
/// The on-screen menu's navigation only: pages, two-press confirm for Reset, idle close.
/// Main page: the running table's values and Reset table (asked twice).
/// Display page: where the pop-up and the menu sit.
/// Levels live in the engine, which applies the returned effects.
/// </summary>
public sealed class OverlayMenu(long nowMs)
{
    public const int IdleTimeoutMs = 15_000;
    public const int ResetConfirmMs = 3_000;

    private static readonly MenuRow[] MainRows = [.. Enum.GetValues<MenuRow>().TakeWhile(r => r != MenuRow.Window)];
    private static readonly MenuRow[] DisplayRows = [.. Enum.GetValues<MenuRow>().SkipWhile(r => r != MenuRow.Window)];

    private long _lastInputMs = nowMs;
    private long _armedAtMs;

    public MenuPage Page { get; private set; } = MenuPage.Main;
    public MenuRow Selected { get; private set; } = MenuRow.TableVolume;
    public OverlayKind EditingWindow { get; private set; } = OverlayKind.Popup;
    public bool ResetArmed { get; private set; }
    public bool IsClosed { get; private set; }

    public static IReadOnlyList<MenuRow> Rows(MenuPage page) => page == MenuPage.Main ? MainRows : DisplayRows;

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

        if (Selected != MenuRow.Reset) ResetArmed = false;

        switch (Selected)
        {
            case MenuRow.Display: Go(MenuPage.Display, MenuRow.Window); return null;
            case MenuRow.Back: Go(MenuPage.Main, MenuRow.Display); return null;
            case MenuRow.Window:
                EditingWindow = EditingWindow == OverlayKind.Popup ? OverlayKind.Menu : OverlayKind.Popup;
                return null;
            case MenuRow.Reset:
                if (!ResetArmed) { ResetArmed = true; _armedAtMs = nowMs; return null; }
                ResetArmed = false;
                return new MenuEffect(MenuRow.Reset, +1, EditingWindow);
            default:
                return new MenuEffect(Selected, command == MenuCommand.Increase ? +1 : -1, EditingWindow);
        }
    }

    public void Tick(long nowMs)
    {
        if (IsClosed) return;
        if (nowMs - _lastInputMs >= IdleTimeoutMs) IsClosed = true;
        if (ResetArmed && nowMs - _armedAtMs > ResetConfirmMs) ResetArmed = false;
    }

    private void Move(int step)
    {
        ResetArmed = false;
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
