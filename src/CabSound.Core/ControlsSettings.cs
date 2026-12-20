using System.Text.Json.Serialization;

namespace CabSound.Core;

[JsonConverter(typeof(JsonStringEnumConverter<ControlPreset>))]
/// <summary>PinVol = the default layout (Joystick 22 menu key). Minimal is only read from old files and migrated.</summary>
public enum ControlPreset { PinVol, Minimal, Custom }

/// <summary>
/// One configurable action binding saved in CabSound.json.
/// EitherCtrl = true means a leading Ctrl key matches both Left Ctrl and Right Ctrl (Magna Save).
/// </summary>
public sealed record ActionBinding(
    CabAction Action,
    List<InputId> Inputs,
    bool Hold = false,
    int HoldMs = 0,
    bool Combo = false,
    bool EitherCtrl = false)
{
    /// <summary>Expands into runtime bindings for ButtonPresses (two bindings when EitherCtrl is set).</summary>
    public IEnumerable<Binding> ToRuntimeBindings()
    {
        if (Inputs.Count == 0) yield break;
        if (EitherCtrl && Inputs.Count >= 2 && Inputs[0].Kind == InputKind.Key && InputNames.IsCtrl(Inputs[0].Code))
        {
            var rest = Inputs.Skip(1).ToList();
            yield return new Binding(Action, [InputId.Key(InputNames.VkLeftCtrl), .. rest], Hold, HoldMs, Combo);
            yield return new Binding(Action, [InputId.Key(InputNames.VkRightCtrl), .. rest], Hold, HoldMs, Combo);
            yield break;
        }
        yield return new Binding(Action, Inputs, Hold, HoldMs, Combo);
    }
}

/// <summary>
/// Saved cabinet control configuration: preset template, per-action bindings, and on-screen menu keys.
/// </summary>
public sealed record ControlsSettings(
    ControlPreset Layout,
    List<ActionBinding> Bindings,
    bool AutoMenuKeys = true,
    MenuKeys? CustomMenuKeys = null)
{
    /// <summary>The one button that opens the menu (and closes it again): joystick button 22.</summary>
    public static readonly InputId DefaultMenuButton = InputId.Joy(22);

    /// <summary>
    /// The only key you can set. Every level (table, backbox, front, rear, global, night mode)
    /// changes in the on-screen menu, which this key opens and closes.
    /// </summary>
    public static readonly IReadOnlyList<CabAction> ConfigurableActions = [CabAction.OpenMenu];

    /// <summary>
    /// Brings an old CabSound.json up to date: the old PinVol / Minimal presets (a key for every level)
    /// become the default layout; a Custom layout keeps only its menu key. Menu-key settings stay.
    /// </summary>
    public ControlsSettings MigrateOldLayout() => Layout switch
    {
        ControlPreset.Custom when Bindings.All(b => b.Action == CabAction.OpenMenu) => this,
        ControlPreset.Custom => this with { Bindings = Bindings.Where(b => b.Action == CabAction.OpenMenu).ToList() },
        ControlPreset.PinVol when SameBindings(PinVol()) => this,
        _ => PinVol(AutoMenuKeys, CustomMenuKeys),
    };

    private bool SameBindings(ControlsSettings other) =>
        Bindings.Count == other.Bindings.Count
        && Bindings.Zip(other.Bindings).All(p => p.First.Action == p.Second.Action
            && p.First.Hold == p.Second.Hold && p.First.HoldMs == p.Second.HoldMs
            && p.First.Combo == p.Second.Combo && p.First.EitherCtrl == p.Second.EitherCtrl
            && p.First.Inputs.SequenceEqual(p.Second.Inputs));

    /// <summary>
    /// True if this input is the menu key as a plain press, so pressing it again while the menu is open closes it.
    /// A hold or a combo can't close the menu that way (use Start).
    /// </summary>
    public bool ClosesMenu(InputId input) =>
        Find(CabAction.OpenMenu) is { Hold: false, Combo: false, Inputs: [var only] } && only == input;

    /// <summary>Standard VPX defaults used as fallback when CustomMenuKeys is first enabled.</summary>
    public static readonly MenuKeys DefaultMenuKeys = new(
        LeftFlipper: InputNames.VkLeftShift,
        RightFlipper: InputNames.VkRightShift,
        LeftMagna: InputNames.VkLeftCtrl,
        RightMagna: InputNames.VkRightCtrl,
        Start: 0x31, // '1'
        Pause: 0x50  // 'P'
    );

    /// <summary>Shared default PinVol instance so ControlsOrDefault doesn't allocate a new object on every read.</summary>
    public static readonly ControlsSettings DefaultPinVol = PinVol();

    /// <summary>Value equality (unlike record ==, compares the Bindings list and each binding's Inputs by value).</summary>
    public bool SameAs(ControlsSettings? other)
    {
        if (ReferenceEquals(this, other)) return true;
        if (other is null || Layout != other.Layout || AutoMenuKeys != other.AutoMenuKeys
            || CustomMenuKeys != other.CustomMenuKeys || Bindings.Count != other.Bindings.Count)
            return false;
        for (var i = 0; i < Bindings.Count; i++)
        {
            var a = Bindings[i];
            var b = other.Bindings[i];
            if (a.Action != b.Action || a.Hold != b.Hold || a.HoldMs != b.HoldMs
                || a.Combo != b.Combo || a.EitherCtrl != b.EitherCtrl
                || !a.Inputs.SequenceEqual(b.Inputs))
                return false;
        }
        return true;
    }

    /// <summary>The default layout: joystick button 22 opens and closes the menu, nothing else has a key.</summary>
    public static ControlsSettings PinVol(bool autoMenuKeys = true, MenuKeys? customMenuKeys = null) => new(
        ControlPreset.PinVol,
        [new ActionBinding(CabAction.OpenMenu, [DefaultMenuButton])],
        autoMenuKeys, customMenuKeys);

    public static ControlsSettings ForPreset(ControlPreset preset, ControlsSettings current) => preset switch
    {
        ControlPreset.PinVol => PinVol(current.AutoMenuKeys, current.CustomMenuKeys),
        _ => current with { Layout = ControlPreset.Custom },
    };

    public ActionBinding? Find(CabAction action) => Bindings.FirstOrDefault(b => b.Action == action);

    public List<Binding> ToRuntimeBindings() => Bindings.SelectMany(b => b.ToRuntimeBindings()).ToList();

    public bool UsesJoystick() => Bindings.Any(b => b.Inputs.Any(i => i.Kind == InputKind.Joystick));

    /// <summary>Replaces (or adds) the binding for one action and switches to Custom layout.</summary>
    public ControlsSettings WithBinding(ActionBinding binding)
    {
        var list = Bindings.Where(b => b.Action != binding.Action).ToList();
        if (binding.Inputs.Count > 0) list.Add(binding);
        return this with { Layout = ControlPreset.Custom, Bindings = list };
    }

    /// <summary>Clears one action's binding and switches to Custom layout.</summary>
    public ControlsSettings ClearAction(CabAction action) =>
        this with { Layout = ControlPreset.Custom, Bindings = Bindings.Where(b => b.Action != action).ToList() };

    /// <summary>Changes Tap / Hold trigger for an existing action binding.</summary>
    public ControlsSettings WithTrigger(CabAction action, bool hold, int holdMs)
    {
        var existing = Find(action);
        if (existing is null) return this;
        var updated = existing with
        {
            Hold = hold,
            HoldMs = hold ? holdMs : 0,
            // Hold doesn't combine with Combo
            Combo = !hold && existing.Inputs.Count >= 2,
        };
        return WithBinding(updated);
    }

    /// <summary>Creates a binding from captured inputs (1 input = tap/hold, 2 inputs = combo).</summary>
    public static ActionBinding FromCaptured(CabAction action, IReadOnlyList<InputId> inputs, ActionBinding? existing)
    {
        var list = inputs.ToList();
        var isCombo = list.Count >= 2;
        var hold = !isCombo && (existing?.Hold ?? false);
        var holdMs = hold ? (existing?.HoldMs ?? 1000) : 0;
        var eitherCtrl = isCombo && list[0].Kind == InputKind.Key && InputNames.IsCtrl(list[0].Code);
        return new ActionBinding(action, list, Hold: hold, HoldMs: holdMs, Combo: isCombo, EitherCtrl: eitherCtrl);
    }

    /// <summary>Resolves the active on-screen menu keys: VPX's keys when AutoMenuKeys is on, else CustomMenuKeys.</summary>
    public MenuKeys? ResolveMenuKeys(MenuKeys? vpxKeys) =>
        AutoMenuKeys ? vpxKeys : (CustomMenuKeys ?? vpxKeys ?? DefaultMenuKeys);
}
