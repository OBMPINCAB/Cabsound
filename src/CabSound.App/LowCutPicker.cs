using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using CabSound.Core;

namespace CabSound.App;

/// <summary>A labelled drop-down for one table's low cut: Cabinet default / Off / 40 / 60 / 90 / 120 Hz.</summary>
public sealed class LowCutPicker : DockPanel
{
    private readonly ComboBox _box = new() { Width = 170, HorizontalAlignment = HorizontalAlignment.Left };
    private bool _showing;

    /// <summary>The owner picked another choice (not raised by Show).</summary>
    public event Action<int?>? Changed;

    public LowCutPicker(string label)
    {
        Margin = new Thickness(0, 6, 0, 0);
        Children.Add(new TextBlock { Text = label, Width = 160, VerticalAlignment = VerticalAlignment.Center });
        Children.Add(_box);
        _box.ItemsSource = LowCutChoices.All.Select(LowCutChoices.Label).ToList();
        _box.SelectionChanged += (_, _) =>
        {
            if (!_showing && _box.SelectedIndex >= 0) Changed?.Invoke(LowCutChoices.All[_box.SelectedIndex]);
        };
    }

    public void Show(int? value)
    {
        _showing = true;
        _box.SelectedIndex = LowCutChoices.All.ToList().IndexOf(value); // -1 (blank) for a value not in the list
        _showing = false;
    }

    /// <summary>
    /// Sends a picked low cut to the engine (with an undo point). The first risky exciter choice
    /// (Off or under 60 Hz) shows a one-time rattle warning.
    /// </summary>
    public static void Apply(Workers workers, EngineState state, string table, LowCutGroup group, int? value)
    {
        if (LowCutChoices.IsRisky(group, value) && !state.Sound.RattleWarned)
        {
            MessageBox.Show("Low cuts under 60 Hz (or Off) send deep bass to the exciters. Listen for rattle and go back up if you hear it.",
                "CabSound", MessageBoxButton.OK, MessageBoxImage.Warning);
            workers.Run((e, now) => e.SetSound(e.State.Sound with { RattleWarned = true }, now));
        }
        workers.Run((e, now) => { e.SaveUndoPoint([table]); e.SetLowCut(table, group, value, now); });
    }
}
