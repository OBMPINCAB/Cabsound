using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using CabSound.Core;

namespace CabSound.App;

/// <summary>
/// The on-screen cabinet menu: table name, one line per menu row with its value, selected row
/// highlighted. Like the pop-up it never takes focus or clicks; position/size in screen pixels,
/// content rotated for the cabinet. The input thread drives it; this only draws.
/// </summary>
public sealed class MenuWindow : Window
{
    private OverlayPlacement _placement;
    private readonly Border _box;
    private readonly TextBlock _header = Text(30);
    private readonly StackPanel _rows = new();

    public MenuWindow(OverlayPlacement placement)
    {
        _placement = placement;
        OverlayWindow.Prepare(this);

        var footer = Text(20);
        footer.Text = "Flippers: move · Magna: change · Start or Vol Up: close";
        footer.Foreground = Brushes.LightGray;
        footer.HorizontalAlignment = HorizontalAlignment.Center;
        _header.HorizontalAlignment = HorizontalAlignment.Center;
        _header.Margin = new Thickness(0, 0, 0, 12);

        var layout = new DockPanel();
        DockPanel.SetDock(_header, Dock.Top);
        DockPanel.SetDock(footer, Dock.Bottom);
        layout.Children.Add(_header);
        layout.Children.Add(footer);
        layout.Children.Add(_rows);

        // Content is laid out at the base box size (100 %); the Viewbox scales it to the window
        _box = new Border { CornerRadius = new CornerRadius(12), Padding = new Thickness(24), Child = layout };
        Content = new Viewbox { Stretch = Stretch.Fill, Child = _box };
        ApplyLook();
    }

    /// <summary>Draws the menu with the engine's current values and shows it at its placement. UI thread.</summary>
    public void Show(OverlayMenu menu, EngineState s)
    {
        _header.Text = TableSearch.DisplayName(s.Table);
        _rows.Children.Clear();
        foreach (var row in OverlayMenu.Rows(menu.Page))
        {
            var (value, warn) = Value(row, menu, s);
            _rows.Children.Add(Line(Label(row, s), value, warn, row == menu.Selected));
        }
        OverlayWindow.ShowAt(this, _placement);
    }

    public void HideMenu() => Hide();

    /// <summary>New placement (rotation, size, opacity, position); a visible menu moves at once. UI thread.</summary>
    public void Place(OverlayPlacement p)
    {
        if (p == _placement) return;
        _placement = p;
        ApplyLook();
        if (IsVisible) OverlayWindow.ShowAt(this, _placement);
    }

    private void ApplyLook()
    {
        _box.Width = _placement.Width;
        _box.Height = _placement.Height;
        _box.LayoutTransform = new RotateTransform(_placement.Rotation);
        _box.Background = OverlayWindow.Backdrop(_placement.OpacityPercent);
    }

    private static string Label(MenuRow row, EngineState s) => row switch
    {
        MenuRow.TableVolume => "Table volume",
        MenuRow.Preset => "Preset",
        MenuRow.Backbox => "Backbox",
        MenuRow.FrontExciters => "Front exciters",
        MenuRow.RearExciters => "Rear exciters",
        MenuRow.BackboxLowCut => "Backbox low cut",
        MenuRow.ExciterLowCut => "Exciter low cut",
        MenuRow.GlobalVolume => s.NightMode ? "Night volume" : "Global volume",
        MenuRow.NightMode => "Night mode",
        MenuRow.Reset => "Reset table",
        MenuRow.Save => "Save / reset ›",
        MenuRow.BackToPreset => "Back to preset",
        MenuRow.SaveToPreset => "Save sound to preset",
        MenuRow.AllOnPreset => "All tables on preset",
        MenuRow.Display => "Display ›",
        MenuRow.Window => "Window",
        MenuRow.Rotation => "Rotation",
        MenuRow.Position => "Position",
        MenuRow.NudgeAlong => "Nudge along",
        MenuRow.NudgeToward => "Nudge toward backbox",
        MenuRow.Size => "Size",
        MenuRow.Opacity => "Opacity",
        MenuRow.Monitor => "Monitor",
        _ => "‹ Back",
    };

    /// <summary>The row's value; warn = shown in orange (SSF at its limit, reset armed).</summary>
    private static (string Value, bool Warn) Value(MenuRow row, OverlayMenu menu, EngineState s)
    {
        var t = s.Levels;
        var p = s.Overlays.Get(menu.EditingWindow);
        var (preset, sum) = (s.CurrentPreset, s.Effective);
        // Level rows show what the table really gets (preset + own adjustment); orange at a limit
        (string, bool) Db(int db, SsfGroup group) =>
            ($"{db:+0;-0;0} dB", PresetLevels.AtLimit(t, preset, group, s.CutLimitDb, s.BoostLimitDb));

        return row switch
        {
            MenuRow.TableVolume => ($"{t.Volume}", false),
            MenuRow.Preset => (preset.Name, false),
            MenuRow.Backbox => Db(sum.BackglassDb, SsfGroup.Backglass),
            MenuRow.FrontExciters => Db(sum.FrontDb, SsfGroup.Front),
            MenuRow.RearExciters => Db(sum.RearDb, SsfGroup.Rear),
            MenuRow.BackboxLowCut => (LowCutChoices.TableLabel(preset, LowCutGroup.Backbox, t.BackboxLowCut), false),
            MenuRow.ExciterLowCut => LowCutChoices.IsRisky(preset, LowCutGroup.Exciters, t.ExciterLowCut, s.ExciterLimit)
                ? (LowCutChoices.TableLabel(preset, LowCutGroup.Exciters, t.ExciterLowCut) + " (listen for rattle)", true)
                : (LowCutChoices.TableLabel(preset, LowCutGroup.Exciters, t.ExciterLowCut), false),
            MenuRow.GlobalVolume => ($"{(s.NightMode ? s.NightVolume : s.GlobalVolume)}", false),
            MenuRow.NightMode => (s.NightMode ? "On" : "Off", false),
            // Save page: one press arms (orange), the second within 3 s does it
            MenuRow.BackToPreset => menu.Armed == row ? ("Press again to clear", true) : ("own changes off", false),
            MenuRow.SaveToPreset => menu.Armed == row ? ("Press again to save", true) : (preset.Name, false),
            MenuRow.AllOnPreset => menu.Armed == row ? ("Press again: all tables", true) : (preset.Name, false),
            MenuRow.Reset => menu.ResetArmed ? ("Press again to reset", true) : ("System volume, 0 dB", false),
            MenuRow.Window => (menu.EditingWindow == OverlayKind.Popup ? "Pop-up" : "Menu", false),
            MenuRow.Rotation => ($"{p.Rotation}°", false),
            MenuRow.Position => (p.Position switch
            {
                OverlayPosition.LockdownBar => "Lockdown bar",
                OverlayPosition.Middle => "Middle",
                _ => "Backbox",
            }, false),
            MenuRow.NudgeAlong => ($"{p.Along:+0;-0;0} px", false),
            MenuRow.NudgeToward => ($"{p.Toward:+0;-0;0} px", false),
            MenuRow.Size => ($"{p.SizePercent} %", false),
            MenuRow.Opacity => ($"{p.OpacityPercent} %", false),
            MenuRow.Monitor => (p.Monitor?.TrimStart('\\', '.') ?? "Primary", false),
            _ => ("", false),
        };
    }

    private static Border Line(string label, string value, bool warn, bool selected)
    {
        var name = Text(28);
        name.Text = label;
        var shown = Text(28);
        shown.Text = value;
        shown.HorizontalAlignment = HorizontalAlignment.Right;
        if (warn) shown.Foreground = Brushes.OrangeRed;

        var grid = new Grid { ColumnDefinitions = { new ColumnDefinition(), new ColumnDefinition { Width = GridLength.Auto } } };
        Grid.SetColumn(shown, 1);
        grid.Children.Add(name);
        grid.Children.Add(shown);
        return new Border
        {
            Child = grid,
            Padding = new Thickness(16, 8, 16, 8),
            CornerRadius = new CornerRadius(8),
            Background = selected ? new SolidColorBrush(Color.FromArgb(0xC0, 0x00, 0x8C, 0xC8)) : Brushes.Transparent,
        };
    }

    private static TextBlock Text(double size) => new()
    {
        FontSize = size, Foreground = Brushes.White, TextTrimming = TextTrimming.CharacterEllipsis,
        VerticalAlignment = VerticalAlignment.Center,
    };
}
