using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using CabSound.Core;

namespace CabSound.App;

/// <summary>
/// "Put on preset…": pick one of the six presets for the selected tables, and whether the tables' own
/// adjustments are cleared too. Returns null when cancelled.
/// </summary>
public sealed class PutOnPresetDialog : Window
{
    private readonly ListBox _list = new();
    private readonly CheckBox _clear = new()
    {
        Content = "Also clear the tables' own adjustments (levels to 0, own low cuts removed; volume kept)",
        Margin = new Thickness(0, 12, 0, 0),
    };

    private PutOnPresetDialog(int tableCount, IReadOnlyList<Preset> presets)
    {
        Title = "Put on preset…";
        Width = 520;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        for (var i = 0; i < presets.Count; i++) _list.Items.Add($"{i + 1}.  {presets[i].Name}");
        _list.SelectedIndex = 0;

        var ok = new Button { Content = "Put on preset", IsDefault = true, MinWidth = 110 };
        var cancel = new Button { Content = "Cancel", IsCancel = true, Width = 90, Margin = new Thickness(8, 0, 0, 0) };
        ok.Click += (_, _) => DialogResult = true;
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
        buttons.Children.Add(ok);
        buttons.Children.Add(cancel);

        var panel = new StackPanel { Margin = new Thickness(16) };
        panel.Children.Add(new TextBlock
        {
            Text = tableCount == 1 ? "Which preset should this table follow?" : $"Which preset should these {tableCount} tables follow?",
            Margin = new Thickness(0, 0, 0, 6),
        });
        panel.Children.Add(_list);
        panel.Children.Add(_clear);
        panel.Children.Add(buttons);
        Content = panel;
    }

    public static (int Preset, bool ClearOwn)? Pick(Window? owner, int tableCount, IReadOnlyList<Preset> presets)
    {
        var d = new PutOnPresetDialog(tableCount, presets) { Owner = owner };
        return d.ShowDialog() == true && d._list.SelectedIndex >= 0 ? (d._list.SelectedIndex, d._clear.IsChecked == true) : null;
    }
}
