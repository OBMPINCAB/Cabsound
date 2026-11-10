using System;
using System.Threading;
using System.Windows;

namespace CabSound.App;

/// <summary>Tray app: no main window. Start-up flow in StartupFlow, running pieces in CabSoundApp.</summary>
public partial class App : Application
{
    private Mutex? _single;
    private CabSoundApp? _app;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _single = new Mutex(true, "CabSound.App", out var first);
        if (!first) { Shutdown(); return; }

        Log.Init(AppContext.BaseDirectory);
        DispatcherUnhandledException += (_, ex) => { Log.Write($"UI error: {ex.Exception}"); ex.Handled = true; };
        AppDomain.CurrentDomain.UnhandledException += (_, ex) => Log.Write($"Fatal: {ex.ExceptionObject}");

        _app = StartupFlow.Run();
        if (_app is null) Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _single?.Dispose();
        base.OnExit(e);
    }
}
