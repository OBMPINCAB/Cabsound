using CabSound.Core;
using Xunit;

namespace CabSound.Core.Tests;

public sealed class ControlsSettingsTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("cabsound-controls-").FullName;

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    private static readonly CabAction[] NoKey =
    [
        CabAction.TableUp, CabAction.TableDown, CabAction.NightMode,
        CabAction.BackglassUp, CabAction.BackglassDown, CabAction.FrontUp, CabAction.FrontDown,
        CabAction.RearUp, CabAction.RearDown, CabAction.GlobalUp, CabAction.GlobalDown,
    ];

    [Fact]
    public void DefaultLayout_HasOnlyJoystickButton22_ForTheMenu()
    {
        var controls = ControlsSettings.PinVol();
        var runtime = controls.ToRuntimeBindings();

        Assert.Equal(ControlPreset.PinVol, controls.Layout);
        Assert.True(controls.UsesJoystick());
        var only = Assert.Single(runtime);
        Assert.Equal(CabAction.OpenMenu, only.Action);
        Assert.Equal([InputId.Joy(22)], only.Inputs);
        Assert.False(only.Hold);
    }

    [Fact]
    public void OnlyTheMenuIsBindable_EverythingElseIsMenuOnly()
    {
        Assert.Equal([CabAction.OpenMenu], ControlsSettings.ConfigurableActions);
        foreach (var action in NoKey) Assert.Null(ControlsSettings.PinVol().Find(action));
    }

    [Fact]
    public void WithBinding_AndClearAction_SwitchToCustomAndTrackJoystick()
    {
        var controls = ControlsSettings.PinVol()
            .WithBinding(ControlsSettings.FromCaptured(CabAction.OpenMenu, [InputId.Joy(20)], null));

        Assert.Equal(ControlPreset.Custom, controls.Layout);
        Assert.Equal([InputId.Joy(20)], controls.Find(CabAction.OpenMenu)!.Inputs);

        var cleared = controls.ClearAction(CabAction.OpenMenu);
        Assert.Null(cleared.Find(CabAction.OpenMenu));
        Assert.False(cleared.UsesJoystick());
    }

    [Fact]
    public void FromCaptured_ComboWithCtrlSetsEitherCtrl_AndDisablesHold()
    {
        var existing = new ActionBinding(CabAction.OpenMenu, [InputId.Key(0xAF)], Hold: true, HoldMs: 1000);
        var updated = ControlsSettings.FromCaptured(CabAction.OpenMenu, [InputId.Key(InputNames.VkLeftCtrl), InputId.Key(0x73)], existing);

        Assert.True(updated.Combo);
        Assert.True(updated.EitherCtrl);
        Assert.False(updated.Hold);
        Assert.Equal("Ctrl + F4", InputNames.Format(updated));
    }

    [Fact]
    public void WithTrigger_TogglesHoldAndClearsCombo()
    {
        var controls = ControlsSettings.PinVol()
            .WithTrigger(CabAction.OpenMenu, hold: true, holdMs: 2000);

        Assert.Equal(ControlPreset.Custom, controls.Layout);
        Assert.Equal(2000, controls.Find(CabAction.OpenMenu)!.HoldMs);
    }

    [Fact]
    public void ResolveMenuKeys_FollowsAutoSetting()
    {
        var vpx = new MenuKeys(0xA0, 0xA1, 0xA2, 0xA3, 0x31, 0x50);
        var custom = new MenuKeys(0x41, 0x42, 0x43, 0x44, 0x45, 0x46);

        Assert.Equal(vpx, ControlsSettings.PinVol(autoMenuKeys: true, customMenuKeys: custom).ResolveMenuKeys(vpx));
        Assert.Equal(custom, ControlsSettings.PinVol(autoMenuKeys: false, customMenuKeys: custom).ResolveMenuKeys(vpx));
        Assert.Equal(ControlsSettings.DefaultMenuKeys, ControlsSettings.PinVol(autoMenuKeys: false).ResolveMenuKeys(null));
    }

    [Theory]
    [InlineData(22, true)]
    [InlineData(21, false)]
    public void MenuButton_ClosesTheOpenMenu_OtherInputsDoNot(int button, bool closes) =>
        Assert.Equal(closes, ControlsSettings.PinVol().ClosesMenu(InputId.Joy(button)));

    [Fact]
    public void ClosesMenu_OnlyForAPlainSinglePress()
    {
        var hold = ControlsSettings.PinVol().WithTrigger(CabAction.OpenMenu, hold: true, holdMs: 1000);
        var combo = ControlsSettings.PinVol()
            .WithBinding(ControlsSettings.FromCaptured(CabAction.OpenMenu, [InputId.Key(InputNames.VkLeftCtrl), InputId.Key(0x73)], null));
        var none = ControlsSettings.PinVol().ClearAction(CabAction.OpenMenu);

        Assert.False(hold.ClosesMenu(InputId.Joy(22)));
        Assert.False(combo.ClosesMenu(InputId.Key(0x73)));
        Assert.False(none.ClosesMenu(InputId.Joy(22)));
    }

    [Fact]
    public void ControlsSettings_RoundTripsInCabSoundJson()
    {
        var path = Path.Combine(_dir, CabSoundDataFile.FileName);
        var controls = ControlsSettings.PinVol(autoMenuKeys: false, customMenuKeys: ControlsSettings.DefaultMenuKeys)
            .WithBinding(new ActionBinding(CabAction.OpenMenu, [InputId.Joy(21)]));

        CabSoundDataFile.Save(path, CabSoundData.Defaults() with { Controls = controls });
        var loaded = CabSoundDataFile.Load(path);

        Assert.Equal(ControlPreset.Custom, loaded.Controls!.Layout);
        Assert.False(loaded.Controls.AutoMenuKeys);
        Assert.Equal(ControlsSettings.DefaultMenuKeys, loaded.Controls.CustomMenuKeys);
        Assert.Equal([InputId.Joy(21)], loaded.Controls.Find(CabAction.OpenMenu)!.Inputs);
    }

    [Theory]
    [InlineData(ControlPreset.PinVol)]
    [InlineData(ControlPreset.Minimal)]
    public void Load_OldPresetLayouts_BecomeTheJoystick22Layout_KeepingMenuKeySettings(ControlPreset oldLayout)
    {
        var path = Path.Combine(_dir, CabSoundDataFile.FileName);
        var old = new ControlsSettings(oldLayout,
        [
            new ActionBinding(CabAction.TableUp, [InputId.Key(0xAF)]),
            new ActionBinding(CabAction.FrontUp, [InputId.Joy(17)]),
            new ActionBinding(CabAction.OpenMenu, [InputId.Key(0xA2), InputId.Key(0xAF)], Combo: true, EitherCtrl: true),
        ], AutoMenuKeys: false, CustomMenuKeys: ControlsSettings.DefaultMenuKeys);

        CabSoundDataFile.Save(path, CabSoundData.Defaults() with { Controls = old });
        var loaded = CabSoundDataFile.Load(path).Controls!;

        Assert.True(loaded.SameAs(ControlsSettings.PinVol(autoMenuKeys: false, customMenuKeys: ControlsSettings.DefaultMenuKeys)));
    }

    [Fact]
    public void Load_OldCustomLayout_KeepsOnlyItsMenuBinding()
    {
        var path = Path.Combine(_dir, CabSoundDataFile.FileName);
        var old = new ControlsSettings(ControlPreset.Custom,
        [
            new ActionBinding(CabAction.TableDown, [InputId.Joy(21)]),
            new ActionBinding(CabAction.NightMode, [InputId.Joy(5)]),
            new ActionBinding(CabAction.OpenMenu, [InputId.Joy(9)]),
        ]);

        CabSoundDataFile.Save(path, CabSoundData.Defaults() with { Controls = old });
        var loaded = CabSoundDataFile.Load(path).Controls!;

        Assert.Equal(ControlPreset.Custom, loaded.Layout);
        var only = Assert.Single(loaded.Bindings);
        Assert.Equal([InputId.Joy(9)], only.Inputs);
    }

    [Fact]
    public void Engine_SetControls_SavesAndSupportsUndo()
    {
        var saves = new List<CabSoundData>();
        var output = new CaptureOutput(saves);
        var engine = new CabSoundEngine(CabSoundData.Defaults(), output);

        engine.SaveSettingsUndoPoint();
        engine.SetControls(ControlsSettings.PinVol().ClearAction(CabAction.OpenMenu), 100);
        Assert.Equal(ControlPreset.Custom, engine.State.ControlsOrDefault.Layout);

        engine.Tick(3000);
        Assert.Equal(ControlPreset.Custom, saves[^1].Controls!.Layout);

        engine.Undo(4000);
        Assert.Equal(ControlPreset.PinVol, engine.State.ControlsOrDefault.Layout);
    }

    [Fact]
    public void ControlsOrDefault_IsStableAndValueEqualAcrossEngineUpdates()
    {
        var engine = new CabSoundEngine(CabSoundData.Defaults(), new CaptureOutput([]));
        var before = engine.State.ControlsOrDefault;

        engine.TableChanged("VP.Test", 10);
        engine.Handle(CabAction.TableUp, 20);
        var after = engine.State.ControlsOrDefault;

        Assert.Same(before, after);
        Assert.True(before.SameAs(after));
        Assert.True(ControlsSettings.PinVol().SameAs(ControlsSettings.PinVol()));
        Assert.False(ControlsSettings.PinVol().SameAs(ControlsSettings.PinVol().ClearAction(CabAction.OpenMenu)));
    }

    private sealed class CaptureOutput(List<CabSoundData> saves) : IEngineOutput
    {
        public void SetVolume(int percent) { }
        public void WriteInclude(string text) { }
        public void SaveData(CabSoundData data) => saves.Add(data);
        public void ShowPopup(PopupInfo info) { }
    }
}
