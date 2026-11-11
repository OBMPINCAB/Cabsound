using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using CabSound.Core;

namespace CabSound.App;

/// <summary>The CabSound window (desktop monitor): Now Playing, Tables, Calibration. Closing only hides it.</summary>
public sealed class MainWindow : Window
{
    private readonly NowPlayingView _nowPlaying;
    private readonly TablesView _tables;
    private readonly CalibrationView _calibration;
    private bool _closing;

    public MainWindow(Workers workers)
    {
        Title = "CabSound";
        Width = 900;
        Height = 600;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        _nowPlaying = new NowPlayingView(workers);
        _tables = new TablesView(workers);
        _calibration = new CalibrationView(workers);
        Content = new TabControl
        {
            Items =
            {
                new TabItem { Header = "Now Playing", Content = new ScrollViewer { Content = _nowPlaying } },
                new TabItem { Header = "Tables", Content = _tables },
                new TabItem { Header = "Calibration", Content = new ScrollViewer { Content = _calibration } },
            },
        };
    }

    public void ShowState(EngineState s)
    {
        _nowPlaying.ShowState(s);
        _tables.ShowState(s);
        _calibration.ShowState(s);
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
