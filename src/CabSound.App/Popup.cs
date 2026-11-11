using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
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
    private IntPtr _hwnd;

    public Popup(OverlayPlacement placement)
    {
        _placement = placement;
        _bar = new Border
        {
            Background = Brushes.DeepSkyBlue, CornerRadius = new CornerRadius(7),
            RenderTransform = _barScale, RenderTransformOrigin = new Point(0, 0.5),
        };
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Topmost = true;
        ShowInTaskbar = false;
        ShowActivated = false;
        Focusable = false;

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
        SourceInitialized += (_, _) =>
        {
            _hwnd = new WindowInteropHelper(this).Handle;
            var ex = GetWindowLong(_hwnd, GWL_EXSTYLE);
            SetWindowLong(_hwnd, GWL_EXSTYLE, ex | WS_EX_NOACTIVATE | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_TOPMOST);
        };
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

        // First show: invisible until moved, so it never flashes at WPF's default size over the game
        if (!IsVisible) { Opacity = 0; Show(); }
        // Pixels, not WPF units, so it lands exactly where PinVol's pop-up did on a scaled 4K screen
        var r = OverlayLayout.Place(_placement, Monitors.All());
        SetWindowPos(_hwnd, HWND_TOPMOST, r.X, r.Y, r.Width, r.Height, SWP_NOACTIVATE | SWP_SHOWWINDOW);
        Opacity = 1;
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
        _box.Background = new SolidColorBrush(Color.FromArgb((byte)Math.Round(_placement.OpacityPercent * 255 / 100.0), 0x10, 0x10, 0x14));
    }

    private static TextBlock Text(double size) => new()
    {
        FontSize = size, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center,
        TextTrimming = TextTrimming.CharacterEllipsis,
    };

    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_TOPMOST = 0x8, WS_EX_TRANSPARENT = 0x20, WS_EX_TOOLWINDOW = 0x80, WS_EX_NOACTIVATE = 0x08000000;
    private const uint SWP_NOACTIVATE = 0x10, SWP_SHOWWINDOW = 0x40;
    private static readonly IntPtr HWND_TOPMOST = new(-1);

    [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr hWnd, int nIndex);
    [DllImport("user32.dll")] private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
}
