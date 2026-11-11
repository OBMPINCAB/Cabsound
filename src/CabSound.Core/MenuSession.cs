namespace CabSound.Core;

public enum MenuSignalKind { Command, TapPause, Close }

public readonly record struct MenuSignal(MenuSignalKind Kind, MenuCommand Command = default);

/// <summary>
/// Input while the on-screen menu is open: which presses are menu commands (new presses only,
/// repeating while held), when to tap VPX's Pause key, and when the menu closes itself.
/// Feed it every key, open or not, so it knows what is already down.
/// </summary>
public sealed class MenuSession(MenuKeys keys, RepeatTimer<MenuCommand>? repeat = null)
{
    private const int VolumeUp = 0xAF, LeftCtrl = 0xA2, RightCtrl = 0xA3;
    private static readonly MenuSignal TapPause = new(MenuSignalKind.TapPause);
    private static readonly MenuSignal CloseSignal = new(MenuSignalKind.Close);

    private readonly RepeatTimer<MenuCommand> _repeat = repeat ?? new RepeatTimer<MenuCommand>();
    private readonly HashSet<int> _down = [];
    private bool _pausePending;   // wanted a pause but Ctrl is still down
    private bool _pauseTapped;    // a pause was sent, so closing must resume

    public bool IsOpen { get; private set; }

    public IReadOnlyList<MenuSignal> Open(bool pauseTable, long nowMs)
    {
        IsOpen = true;
        _pauseTapped = false;
        _pausePending = pauseTable;
        return TryPause();
    }

    public IReadOnlyList<MenuSignal> Key(int vk, bool down, long nowMs)
    {
        if (!down)
        {
            _down.Remove(vk);
            if (keys.ToCommand(vk) is { } released) _repeat.Stop(released);
            return IsOpen ? TryPause() : [];
        }

        if (!_down.Add(vk) || !IsOpen) return [];   // held-over or repeated press

        if (vk == VolumeUp || keys.ToCommand(vk) == MenuCommand.Close) return CloseNow([CloseSignal], true);
        if (keys.ToCommand(vk) is not { } command) return [];

        _repeat.Start(command, nowMs);
        return [new MenuSignal(MenuSignalKind.Command, command)];
    }

    public IReadOnlyList<MenuSignal> Tick(long nowMs) =>
        IsOpen
            ? _repeat.Tick(nowMs).Select(c => new MenuSignal(MenuSignalKind.Command, c)).ToList()
            : [];

    public IReadOnlyList<MenuSignal> Close(bool tableStillRunning = true) =>
        IsOpen ? CloseNow([], tableStillRunning) : [];

    private IReadOnlyList<MenuSignal> TryPause()
    {
        if (!_pausePending || _down.Contains(LeftCtrl) || _down.Contains(RightCtrl)) return [];
        _pausePending = false;
        _pauseTapped = true;
        return [TapPause];
    }

    private IReadOnlyList<MenuSignal> CloseNow(List<MenuSignal> signals, bool tableStillRunning)
    {
        if (_pauseTapped && tableStillRunning) signals.Add(TapPause);
        IsOpen = false;
        _pausePending = false;
        _pauseTapped = false;
        foreach (var command in Enum.GetValues<MenuCommand>()) _repeat.Stop(command);
        return signals;
    }
}
