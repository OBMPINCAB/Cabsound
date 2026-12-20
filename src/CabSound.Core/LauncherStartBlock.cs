namespace CabSound.Core;

/// <summary>
/// Holds back the Start keys while VPX 10.9's own launcher is showing: there Start opens 10.9's menu
/// (the owner launches tables with the launch button). In a table Start passes as always.
/// Keeps each press whole: the up goes where the down went, also if a table starts or ends in between.
/// Runs on the keyboard-hook thread; the launcher state comes from the table thread.
/// </summary>
public sealed class LauncherStartBlock(IEnumerable<int> startKeys, Func<bool> launcherShowing)
{
    private readonly HashSet<int> _keys = [.. startKeys];
    private readonly object _lock = new();
    private readonly Dictionary<int, bool> _down = []; // Start keys physically down: true = held back
    private int _lastDown;                             // any key

    /// <summary>All keys 10.9 uses for Start.</summary>
    public static IEnumerable<int> StartKeys(IEnumerable<ReservedInput> vpx109) =>
        vpx109.Where(r => r.Name == "StartGameKey" && r.Input.Kind == InputKind.Key).Select(r => r.Input.Code).Distinct();

    /// <summary>10.9 running without a table is its launcher (10.8 without a table is its editor).</summary>
    public static bool IsLauncher(string tableKey, bool is109) => is109 && tableKey == "Visual Pinball";

    /// <summary>True when this key event must be held back from other programs.</summary>
    public bool Decide(int vk, bool down)
    {
        lock (_lock)
        {
            if (down)
            {
                var autoRepeat = vk == _lastDown; // Windows only auto-repeats the key pressed last
                _lastDown = vk;
                if (!_keys.Contains(vk)) return false;
                if (autoRepeat && _down.TryGetValue(vk, out var repeat)) return repeat; // as the first down
                return _down[vk] = launcherShowing();
            }
            return _keys.Contains(vk) && _down.Remove(vk, out var held) && held;
        }
    }
}
