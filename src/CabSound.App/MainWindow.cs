using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using CabSound.Core;

namespace CabSound.App;

/// <summary>The CabSound window (desktop monitor): Now Playing, Tables, Presets, Calibration, Sound, Display. Closing only hides it.</summary>
public sealed class MainWindow : Window
{
    private readonly NowPlayingView _nowPlaying;
    private readonly TablesView _tables;
    private readonly PresetsView _presets;
    private readonly CalibrationView _calibration;
    private readonly SoundView _sound;
    private readonly DisplayView _display;
    private bool _closing;

    public MainWindow(Workers workers, Action<OverlayKind> previewOverlay)
    {
        Title = "CabSound";
        Width = 900;
        Height = 600;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        _nowPlaying = new NowPlayingView(workers);
        _tables = new TablesView(workers);
        _presets = new PresetsView(workers);
        _calibration = new CalibrationView(workers);
        _sound = new SoundView(workers);
        _display = new DisplayView(workers, previewOverlay);
        Content = new TabControl
        {
            Items =
            {
                new TabItem { Header = "Now Playing", Content = new ScrollViewer { Content = _nowPlaying } },
                new TabItem { Header = "Tables", Content = _tables },
                new TabItem { Header = "Presets", Content = _presets },
                new TabItem { Header = "Calibration", Content = new ScrollViewer { Content = _calibration } },
                new TabItem { Header = "Sound", Content = new ScrollViewer { Content = _sound } },
                new TabItem { Header = "Display", Content = new ScrollViewer { Content = _display } },
            },
        };
    }

    public void ShowState(EngineState s)
    {
        _nowPlaying.ShowState(s);
        _tables.ShowState(s);
        _presets.ShowState(s);
        _calibration.ShowState(s);
        _sound.ShowState(s);
        _display.ShowState(s);
    }

    /// <summary>Really closes (app exit).</summary>
    public void CloseForGood()
    {
        _closing = true;
        Close();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_closing)
        {
            e.Cancel = true;
            Hide();
        }
        base.OnClosing(e);
    }
}
