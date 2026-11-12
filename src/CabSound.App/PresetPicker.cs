using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using CabSound.Core;

namespace CabSound.App;

/// <summary>A labelled drop-down for the preset one table follows (the six, by name).</summary>
public sealed class PresetPicker : DockPanel
{
    private readonly ComboBox _box = new() { Width = 220, HorizontalAlignment = HorizontalAlignment.Left };
    private bool _showing;

    /// <summary>The owner picked another preset (not raised by Show).</summary>
    public event Action<int>? Changed;

    public PresetPicker()
    {
        Margin = new Thickness(0, 6, 0, 6);
        Children.Add(new TextBlock { Text = "Preset", Width = 158, VerticalAlignment = VerticalAlignment.Center, FontSize = 14 });
        Children.Add(_box);
        _box.SelectionChanged += (_, _) => { if (!_showing && _box.SelectedIndex >= 0) Changed?.Invoke(_box.SelectedIndex); };
    }

    public void Show(int preset, IReadOnlyList<Preset> presets)
    {
        _showing = true;
        var names = presets.Select((p, i) => $"{i + 1}.  {p.Name}").ToList();
        // Only when a name changed: a new list would close an open drop-down
        if (_box.ItemsSource is not List<string> shown || !shown.SequenceEqual(names)) _box.ItemsSource = names;
        _box.SelectedIndex = Presets.Index(preset);
        _showing = false;
    }
}
