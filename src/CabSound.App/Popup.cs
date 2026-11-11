using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using CabSound.Core;

namespace CabSound.App;

/// <summary>
/// Quick pop-up (PinVol style): table, group and value, fades after ~2 s. Never takes focus or
/// clicks, so the game keeps running. Position/size in screen pixels; content rotated for the cabinet.
/// </summary>
public sealed class Popup : Window
{
    private OverlayPlacement _placement;
    private readonly Border _box;
    private readonly TextBlock _table = Text(16), _group = Text(22), _value = Text(44);
    private readonly DispatcherTimer _hide = new() { Interval = TimeSpan.FromSeconds(2) };
    private const double BarWidth = 260;
    private readonly ScaleTransform _barScale = new(0, 1);
    private readonly Border _bar;

    public Popup(OverlayPlacement placement)
    {
        _placement = placement;
        _bar = new Border
        {
            Background = Brushes.DeepSkyBlue, CornerRadius = new CornerRadius(7),
            RenderTransform = _barScale, RenderTransformOrigin = new Point(0, 0.5),
        };
        OverlayWindow.Prepare(this);

        var panel = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
        panel.Children.Add(_table);
        panel.Children.Add(_group);
        panel.Children.Add(_value);
        panel.Children.Add(new Grid
        {
            Width = BarWidth, Height = 14, Margin = new Thickness(0, 8, 0, 0),
            Children =
            {
                new Border { Background = new SolidColorBrush(Color.FromArgb(0x50, 0xFF, 0xFF, 0xFF)), CornerRadius = new CornerRadius(7) },
                _bar,
            },
        });
        // Content is laid out at the base box size (100 %); the Viewbox scales it to the window
        _box = new Border
        {
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(16),
            Child = panel,
        };
        Content = new Viewbox { Stretch = Stretch.Fill, Child = _box };
        ApplyLook();

        _hide.Tick += (_, _) => { _hide.Stop(); Hide(); };
    }

    public void ShowInfo(PopupInfo info)
    {
        _table.Text = info.Table;
        _group.Text = info.Group;
        _value.Text = info.Value;
        _value.Foreground = info.AtLimit ? Brushes.OrangeRed : Brushes.White;
        _bar.Background = info.AtLimit ? Brushes.OrangeRed : Brushes.DeepSkyBlue;
        // Level bar slides to the new value (PinVol style)
        _barScale.BeginAnimation(ScaleTransform.ScaleXProperty,
            new DoubleAnimation(info.Level, TimeSpan.FromMilliseconds(150)) { EasingFunction = new QuadraticEase() });

        OverlayWindow.ShowAt(this, _placement);
        _hide.Stop();
        _hide.Start();
    }

    /// <summary>New placement (rotation, size, opacity, position); applied on the next show. UI thread.</summary>
    public void Place(OverlayPlacement p)
    {
        if (p == _placement) return;
        _placement = p;
        ApplyLook();
    }

    private void ApplyLook()
    {
        _box.Width = _placement.Width;
        _box.Height = _placement.Height;
        _box.LayoutTransform = new RotateTransform(_placement.Rotation);
        _box.Background = OverlayWindow.Backdrop(_placement.OpacityPercent);
    }

    private static TextBlock Text(double size) => new()
    {
        FontSize = size, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center,
        TextTrimming = TextTrimming.CharacterEllipsis,
    };
}
