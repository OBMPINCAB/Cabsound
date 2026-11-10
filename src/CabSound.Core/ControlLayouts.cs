namespace CabSound.Core;

/// <summary>
/// Ready-made button layouts for your PinOne buttons (numbers from the Probe run).
/// Both layouts: hold Volume Up 1 s = on-screen menu, hold Volume Down 2 s = night mode.
/// </summary>
public static class ControlLayouts
{
    public static readonly InputId VolumeUp = InputId.Joy(20);
    public static readonly InputId VolumeDown = InputId.Joy(21);
    public static readonly InputId BackglassUpButton = InputId.Joy(19);
    public static readonly InputId BackglassDownButton = InputId.Joy(16);
    public static readonly InputId FrontUpButton = InputId.Joy(17);
    public static readonly InputId FrontDownButton = InputId.Joy(18);

    /// <summary>Layout 1: same buttons, same jobs as PinVol.</summary>
    public static List<Binding> PinVolStyle() =>
    [
        new(CabAction.TableUp, [VolumeUp]),
        new(CabAction.TableDown, [VolumeDown]),
        new(CabAction.BackglassUp, [BackglassUpButton]),
        new(CabAction.BackglassDown, [BackglassDownButton]),
        new(CabAction.FrontUp, [FrontUpButton]),
        new(CabAction.FrontDown, [FrontDownButton]),
        .. Shared(),
    ];

    /// <summary>Layout 1 without the holds: every button acts on press (until the menu exists, step F).</summary>
    public static List<Binding> PinVolStylePressOnly() => PinVolStyle().Where(b => !b.Hold).ToList();

    /// <summary>Layout 2: Volume Up/Down adjust the selected group, Backbox Up cycles groups.</summary>
    public static List<Binding> Simple() =>
    [
        new(CabAction.AdjustUp, [VolumeUp]),
        new(CabAction.AdjustDown, [VolumeDown]),
        new(CabAction.NextGroup, [BackglassUpButton]),
        .. Shared(),
    ];

    private static List<Binding> Shared() =>
    [
        new(CabAction.OpenMenu, [VolumeUp], Hold: true, HoldMs: 1000),
        new(CabAction.NightMode, [VolumeDown], Hold: true, HoldMs: 2000),
    ];
}
