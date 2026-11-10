namespace CabSound.Core;

public enum MenuItem { Table, Backglass, Front, Rear, Sub, NightMode }
public enum MenuCommand { Up, Down, Decrease, Increase, Save, Cancel }
public enum MenuState { Open, Saved, Cancelled }

/// <summary>
/// The on-screen menu (like VPX's F12 menu): flippers move, magna saves change the value,
/// Start saves. Changes apply live; Cancel or 15 s without input restores the original.
/// </summary>
public sealed class OverlayMenu
{
    public const int TimeoutMs = 15_000;
    private const int VolumeStep = 2;

    private readonly TableLevel _original;
    private readonly bool _originalNight;
    private readonly int _ssfLimitDb;
    private long _lastInputMs;

    public OverlayMenu(TableLevel level, bool nightMode, int ssfLimitDb, long nowMs)
    {
        _original = Level = level;
        _originalNight = NightMode = nightMode;
        _ssfLimitDb = ssfLimitDb;
        _lastInputMs = nowMs;
    }

    public TableLevel Level { get; private set; }
    public bool NightMode { get; private set; }
    public MenuItem Selected { get; private set; } = MenuItem.Table;
    public MenuState State { get; private set; } = MenuState.Open;

    public static IReadOnlyList<MenuItem> Items { get; } = Enum.GetValues<MenuItem>();

    public void Handle(MenuCommand command, long nowMs)
    {
        if (State != MenuState.Open) return;
        _lastInputMs = nowMs;

        switch (command)
        {
            case MenuCommand.Up: Move(-1); break;
            case MenuCommand.Down: Move(+1); break;
            case MenuCommand.Decrease: Change(-1); break;
            case MenuCommand.Increase: Change(+1); break;
            case MenuCommand.Save: State = MenuState.Saved; break;
            case MenuCommand.Cancel: Restore(); break;
        }
    }

    public void Tick(long nowMs)
    {
        if (State == MenuState.Open && nowMs - _lastInputMs >= TimeoutMs) Restore();
    }

    private void Move(int step)
    {
        var count = Items.Count;
        Selected = Items[((int)Selected + step + count) % count];
    }

    private void Change(int sign)
    {
        int Ssf(int v) => Math.Clamp(v + sign, -_ssfLimitDb, _ssfLimitDb);
        Level = Selected switch
        {
            MenuItem.Table => Level with { Volume = Math.Clamp(Level.Volume + sign * VolumeStep, 0, 100) },
            MenuItem.Backglass => Level with { BackglassDb = Ssf(Level.BackglassDb) },
            MenuItem.Front => Level with { FrontDb = Ssf(Level.FrontDb) },
            MenuItem.Rear => Level with { RearDb = Ssf(Level.RearDb) },
            MenuItem.Sub => Level with { SubDb = Ssf(Level.SubDb) },
            _ => Level,
        };
        if (Selected == MenuItem.NightMode) NightMode = sign > 0;
    }

    private void Restore()
    {
        Level = _original;
        NightMode = _originalNight;
        State = MenuState.Cancelled;
    }
}
