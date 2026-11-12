using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using CabSound.Core;

namespace CabSound.App;

/// <summary>
/// Presets tab: the six presets on the left (name, how many tables use it), the picked one's name, levels
/// and low cuts on the right. A change is heard at once on a running table that is on that preset.
/// </summary>
public sealed class PresetsView : DockPanel
{
    private readonly Workers _workers;
    private readonly ListBox _list = new() { Width = 260 };
    private readonly TextBox _name = new() { Width = 260, MaxLength = Presets.MaxNameLength, HorizontalAlignment = HorizontalAlignment.Left };
    private readonly LevelSlider _backbox = new("Backbox", decibels: true);
    private readonly LevelSlider _front = new("Front exciters", decibels: true);
    private readonly LevelSlider _rear = new("Rear exciters", decibels: true);
    private readonly ComboBox _backboxCut = CutBox();
    private readonly ComboBox _exciterCut = CutBox();
    private readonly Button _copy = new() { Content = "Copy values from…" };
    private readonly Button _undo = new() { Content = "Undo", Margin = new Thickness(8, 0, 0, 0) };
    private EngineState? _state;
    private bool _showing;

    public PresetsView(Workers workers)
    {
        _workers = workers;
        Margin = new Thickness(16);

        var intro = new TextBlock
        {
            Text = "Every table follows one preset. Change a preset and all its tables change; a table's own adjustment " +
                   "is added on top. The amp builds the sub from the backbox channels and the shaker from the exciter " +
                   "channels: a lower cut (or Off) gives more sub / shaker. Under 60 Hz on the exciters: listen for rattle.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 12),
        };
        SetDock(intro, Dock.Top);
        Children.Add(intro);
        SetDock(_list, Dock.Left);
        Children.Add(_list);

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 16, 0, 0) };
        buttons.Children.Add(_copy);
        buttons.Children.Add(_undo);
        var editor = new StackPanel { Margin = new Thickness(16, 0, 0, 0) };
        foreach (UIElement e in new UIElement[]
                 {
                     Row("Name", _name), _backbox, _front, _rear,
                     Row("Backbox low cut (sub)", _backboxCut), Row("Exciter low cut (shaker)", _exciterCut), buttons,
                 })
            editor.Children.Add(e);
        Children.Add(editor);

        _list.SelectionChanged += (_, _) => { if (!_showing) ShowEditor(); };
        _name.LostKeyboardFocus += (_, _) => Rename();
        _name.KeyDown += (_, e) => { if (e.Key == Key.Enter) Rename(); };
        Edit(_backbox, PresetField.Backbox);
        Edit(_front, PresetField.Front);
        Edit(_rear, PresetField.Rear);
        _backboxCut.SelectionChanged += (_, _) => PickCut(_backboxCut, PresetField.BackboxCut, LowCutGroup.Backbox);
        _exciterCut.SelectionChanged += (_, _) => PickCut(_exciterCut, PresetField.ExciterCut, LowCutGroup.Exciters);
        _copy.Click += (_, _) => ShowCopyMenu();
        _undo.Click += (_, _) => _workers.Run((e, now) => e.Undo(now));
    }

    private int Picked => _list.SelectedIndex;

    public void ShowState(EngineState s)
    {
        _state = s;
        var lines = s.Presets.Select((p, i) =>
        {
            var count = s.Tables.Count(t => Presets.Index(t.Preset) == i);
            return $"{i + 1}.  {p.Name}   ({count} {(count == 1 ? "table" : "tables")})";
        }).ToList();
        if (!lines.SequenceEqual(_list.Items.Cast<string>()))
        {
            _showing = true;
            var picked = Picked < 0 ? Presets.Index(s.Levels.Preset) : Picked; // first time: the running table's preset
            _list.Items.Clear();
            foreach (var line in lines) _list.Items.Add(line);
            _list.SelectedIndex = picked;
            _showing = false;
        }
        ShowEditor();
    }

    private void ShowEditor()
    {
        if (_state is not { } s || Picked < 0) return;
        var p = s.Presets[Picked];
        _showing = true;
        if (!_name.IsKeyboardFocused) _name.Text = p.Name;
        _backbox.Show(p.BackboxDb, -s.CutLimitDb, s.BoostLimitDb, "");
        _front.Show(p.FrontDb, -s.CutLimitDb, s.BoostLimitDb, "");
        _rear.Show(p.RearDb, -s.CutLimitDb, s.BoostLimitDb, "");
        _backboxCut.SelectedIndex = LowCutChoices.CabinetChoices.ToList().IndexOf(p.BackboxCut);
        _exciterCut.SelectedIndex = LowCutChoices.CabinetChoices.ToList().IndexOf(p.ExciterCut);
        _undo.IsEnabled = s.CanUndo;
        _showing = false;
    }

    private void Rename()
    {
        if (_showing || _state is not { } s || Picked < 0 || _name.Text.Trim() == s.Presets[Picked].Name) return;
        var (index, name) = (Picked, _name.Text);
        _workers.Run((e, now) => { e.SaveSettingsUndoPoint(); e.RenamePreset(index, name, now); });
    }

    /// <summary>Slider edits change one level of the picked preset, as it is on the engine thread.</summary>
    private void Edit(LevelSlider slider, PresetField field)
    {
        slider.GestureStarted += () => _workers.Run((e, _) => e.SaveSettingsUndoPoint());
        slider.Changed += v => { if (Picked is >= 0 and var index) _workers.Run((e, now) => e.SetPresetValue(index, field, v, now)); };
    }

    /// <summary>The owner picked a low cut; the first risky exciter choice shows the one-time rattle warning.</summary>
    private void PickCut(ComboBox box, PresetField field, LowCutGroup group)
    {
        if (_showing || _state is not { } s || Picked < 0 || box.SelectedIndex < 0) return;
        var (index, choice) = (Picked, LowCutChoices.CabinetChoices[box.SelectedIndex]);
        if (LowCutChoices.IsRisky(group, choice, s.ExciterLimit)) LowCutPicker.WarnOnce(_workers, s);
        _workers.Run((e, now) => { e.SaveSettingsUndoPoint(); e.SetPresetValue(index, field, choice, now); });
    }

    private void ShowCopyMenu()
    {
        if (_state is not { } s || Picked < 0) return;
        var to = Picked;
        var menu = new ContextMenu { PlacementTarget = _copy };
        for (var i = 0; i < s.Presets.Count; i++)
        {
            if (i == to) continue;
            var from = i;
            var item = new MenuItem { Header = $"{i + 1}.  {s.Presets[i].Name}" };
            item.Click += (_, _) => _workers.Run((e, now) => { e.SaveSettingsUndoPoint(); e.CopyPreset(from, to, now); });
            menu.Items.Add(item);
        }
        menu.IsOpen = true;
    }

    private static ComboBox CutBox() => new()
    {
        Width = 220, HorizontalAlignment = HorizontalAlignment.Left,
        ItemsSource = LowCutChoices.CabinetChoices.Select(LowCutChoices.CabinetLabel).ToList(),
    };

    private static DockPanel Row(string label, UIElement control)
    {
        var row = new DockPanel { Margin = new Thickness(0, 6, 0, 6) };
        row.Children.Add(new TextBlock { Text = label, Width = 158, VerticalAlignment = VerticalAlignment.Center, FontSize = 14 });
        row.Children.Add(control);
        return row;
    }
}
