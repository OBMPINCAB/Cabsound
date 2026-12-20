namespace CabSound.Core;

/// <summary>
/// Which flipper/magna presses tick in VPX 10.9's launcher: left keys on the front-left exciter, right keys on
/// the front-right. Only the first down of a press ticks (Windows repeats a held key's down). Every event is
/// tracked, also while inactive, so a key held through CabSound's menu doesn't tick when the menu closes.
/// </summary>
public sealed class TickPresses(MenuKeys keys)
{
    private readonly HashSet<int> _held = [];

    /// <summary>The speaker to tick for this key event, or null.</summary>
    public Speaker? Key(int vk, bool down, bool active)
    {
        Speaker? side =
            vk == keys.LeftFlipper || vk == keys.LeftMagna ? Speaker.FrontLeft :
            vk == keys.RightFlipper || vk == keys.RightMagna ? Speaker.FrontRight :
            null;
        if (side is null) return null;
        if (!down)
        {
            _held.Remove(vk);
            return null;
        }
        return _held.Add(vk) && active ? side : null;
    }
}
