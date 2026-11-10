using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using CabSound.Core;

namespace CabSound.App;

/// <summary>
/// Quick pop-up (PinVol style): table, group and value, fades after ~2 s. Never takes focus or
/// clicks, so the game keeps running. Position/size in screen pixels; content rotated for the cabinet.
/// </summary>
public sealed class Popup : Window
{
    private readonly DisplaySettings _display;
    private readonly TextBlock _table = Text(16), _group = Text(22), _value = Text(44);
    private readonly DispatcherTimer _hide = new() { Interval = TimeSpan.FromSeconds(2) };
    private IntPtr _hwnd;

    public Popup(DisplaySettings display)
    {
        _display = display;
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
        Content = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(0xD0, 0x10, 0x10, 0x14)),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(16),
            Child = panel,
            LayoutTransform = new RotateTransform(display.Rotation),
        };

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

        if (!IsVisible) Show();
        // Pixels, not WPF units, so it lands exactly where PinVol's pop-up did on a scaled 4K screen
        SetWindowPos(_hwnd, HWND_TOPMOST, _display.X, _display.Y, _display.Width, _display.Height, SWP_NOACTIVATE | SWP_SHOWWINDOW);
        _hide.Stop();
        _hide.Start();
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
