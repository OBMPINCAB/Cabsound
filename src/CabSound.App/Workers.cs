using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using CabSound.Core;
using CabSound.Platform;

namespace CabSound.App;

/// <summary>
/// Three background threads. Input: reads PinVol's keys (keyboard hook) every 20 ms and only queues actions.
/// Table: asks Windows which table runs every 2 s and queues changes. Engine: the only thread that
/// touches the engine (actions, ticks, file writes); flushes pending writes when stopping.
/// </summary>
/// <param name="checkPrograms">Called by the engine thread every 2 s (Windows' volume mixer check); null = none.</param>
public sealed class Workers(CabSoundEngine engine, Action? checkPrograms = null)
{
    private readonly BlockingCollection<Action> _queue = new();
    private readonly CancellationTokenSource _stop = new();
    private readonly List<Thread> _threads = [];

    /// <summary>Current table and levels for the tray menu (updated by the engine thread).</summary>
    public volatile string Status = "Starting...";

    public void Start()
    {
        foreach (var (name, loop) in new (string, Action)[] { ("Input", InputLoop), ("Table", TableLoop), ("Engine", EngineLoop) })
        {
            var t = new Thread(() => Guard(name, loop)) { IsBackground = true, Name = $"CabSound {name}" };
            _threads.Add(t);
            t.Start();
        }
    }

    /// <summary>
    /// Stops all threads; the engine thread runs queued presses and writes anything pending first.
    /// Returns false if a thread didn't stop in time (the engine may still be running).
    /// </summary>
    public bool Stop()
    {
        _stop.Cancel();
        var clean = true;
        foreach (var t in _threads)
            if (!t.Join(5000)) { clean = false; Log.Write($"{t.Name} didn't stop within 5 s"); }
        return clean;
    }

    private static long Now => Environment.TickCount64;

    /// <summary>Raised on the input thread when the on-screen menu opens or changes; null = closed.</summary>
    public event Action<OverlayMenu?>? MenuChanged;

    /// <summary>Latest running table key from the table thread (read by the input thread).</summary>
    private volatile string _tableKey = "System";

    // On-screen menu; input thread only. Keys/hold-back/session are null when VPX's keys weren't found.
    private MenuKeys? _menuKeys;
    private MenuHoldBack? _holdBack;
    private MenuSession? _session;
    private OverlayMenu? _menu;
    private string _menuTable = "";
    private bool _menuKeysMissingLogged;
    private bool _pauseTapped; // CabSound really sent the open tap, so it must send the resume tap

    private void InputLoop()
    {
        // PinVol's keys (PinOne sends them for its buttons). The hook only queues; this thread decides.
        var presses = new ButtonPresses(ControlLayouts.PinVolKeys(), 2000);
        var keys = new ConcurrentQueue<(int Vk, bool Down)>();
        _menuKeys = ReadMenuKeys();
        if (_menuKeys is not null)
        {
            _holdBack = new MenuHoldBack(_menuKeys);
            _session = new MenuSession(_menuKeys);
        }
        using var keyboard = new KeyboardWatcher
        {
            // Volume keys are CabSound's: otherwise Windows changes the volume as well.
            // Menu keys: Decide sees every down/up (menu open or not) so each press stays paired.
            HoldBack = (vk, down) => ControlLayouts.IsVolumeKey(vk) || _holdBack?.Decide(vk, down) == true,
        };
        keyboard.Key += (vk, down, _) => keys.Enqueue((vk, down));
        keyboard.Start();
        Log.Write("Listening to PinVol's keys");

        while (!_stop.IsCancellationRequested)
        {
            try
            {
                while (keys.TryDequeue(out var k))
                {
                    var now = Now;
                    var menuWasOpen = _menu is not null;
                    // Every key, before any OpenMenu, so the opening keys are already known as down
                    if (_session is not null) MenuSignals(_session.Key(k.Vk, k.Down, now), now);

                    var input = InputId.Key(k.Vk);
                    if (menuWasOpen)
                    {
                        // Menu presses aren't PinVol presses; releases still go in so nothing stays "down"
                        if (!k.Down) presses.Up(input, now);
                        continue;
                    }
                    foreach (var a in k.Down ? presses.Down(input, now) : presses.Up(input, now)) Fire(a, now);
                }

                var tick = Now;
                var repeats = presses.Tick(tick);
                if (_menu is null) foreach (var a in repeats) Fire(a, tick);
                else MenuTick(tick);
            }
            catch (Exception e) { Log.Write($"Input: {e.Message}"); }
            Thread.Sleep(20);
        }

        try { if (_menu is not null) CloseMenu(); } // CabSound is quitting: keys must not stay held back, the table must resume
        catch (Exception e) { Log.Write($"Closing menu: {e.Message}"); }
    }

    /// <summary>VPX's flipper/magna/Start/Pause keys from VPinballX.ini (read-only, once); null if not found.</summary>
    private static MenuKeys? ReadMenuKeys()
    {
        try
        {
            var ini = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "VPinballX", "VPinballX.ini");
            return File.Exists(ini) ? MenuKeys.FromVpx(ConflictChecker.FromVpxIni(File.ReadAllText(ini))) : null;
        }
        catch (Exception e)
        {
            Log.Write($"Reading VPX keys: {e.Message}");
            return null;
        }
    }

    /// <summary>A PinVol key action: OpenMenu opens the menu here, the rest go to the engine.</summary>
    private void Fire(CabAction action, long now)
    {
        if (action == CabAction.OpenMenu) OpenMenu(now);
        else Queue(action);
    }

    private void OpenMenu(long now)
    {
        if (_session is null)
        {
            if (!_menuKeysMissingLogged) Log.Write("VPX menu keys not found");
            _menuKeysMissingLogged = true;
            return;
        }
        if (_session.IsOpen) return;

        _menu = new OverlayMenu(now);
        _menuTable = _tableKey;
        _pauseTapped = false;
        _holdBack!.SetActive(true);
        Log.Write("Menu opened");
        MenuChanged?.Invoke(_menu);
        MenuSignals(_session.Open(_menuTable.StartsWith("VP."), now), now);
    }

    /// <summary>Idle timeout, reset-confirm expiry and table change.</summary>
    private void MenuTick(long now)
    {
        if (_tableKey != _menuTable) { CloseMenu(tableStillRunning: false); return; } // before any idle close: a gone table isn't paused
        if (_menu is not { } menu) return;

        var armed = menu.ResetArmed;
        menu.Tick(now);
        if (menu.IsClosed) CloseMenu();
        else if (menu.ResetArmed != armed) MenuChanged?.Invoke(menu);
    }

    /// <summary>Acts on the session's signals; ends the menu when the session or the menu has closed.</summary>
    private void MenuSignals(IReadOnlyList<MenuSignal> signals, long now)
    {
        try
        {
            foreach (var s in signals)
            {
                if (s.Kind == MenuSignalKind.TapPause) PauseSignal();
                else if (s.Kind == MenuSignalKind.Command && _menu?.Handle(s.Command, now) is { } effect)
                {
                    var monitors = Monitors.All();
                    Run((e, t) => e.ApplyMenu(effect, monitors, t));
                }
            }
        }
        catch (Exception e) { Log.Write($"Menu: {e.Message}"); }
        finally
        {
            // Even after an error: a closed session or menu must end the menu (hold-back off, table resumed)
            if (_menu is not null && signals.Count > 0)
            {
                if (!_session!.IsOpen || _menu.IsClosed) CloseMenu();
                else MenuChanged?.Invoke(_menu);
            }
        }
    }

    /// <summary>The session wants a pause tap: while it is open that pauses the table, after closing it resumes it.</summary>
    private void PauseSignal()
    {
        if (_session!.IsOpen) _pauseTapped = TapPauseInVpx();
        else if (_pauseTapped) { _pauseTapped = false; TapPauseInVpx(); } // resume only what we paused
    }

    /// <summary>Taps VPX's pause key, but only if VPX has the focus (else the key would go to another program).</summary>
    private bool TapPauseInVpx()
    {
        if (!ForegroundApp.IsVpx())
        {
            Log.Write("Pause key not sent: VPX isn't the foreground window");
            return false;
        }
        KeySender.Tap(_menuKeys!.Pause);
        return true;
    }

    /// <summary>
    /// Closes the session (resumes the table if it paused it; a Close signal already did), stops holding
    /// keys back and hides the menu. Hold-back goes off first, so an error can't leave keys held back.
    /// </summary>
    private void CloseMenu(bool tableStillRunning = true)
    {
        var resume = _session!.Close(tableStillRunning);
        _menu = null;
        _holdBack!.SetActive(false);
        Log.Write("Menu closed");
        foreach (var s in resume)
            if (s.Kind == MenuSignalKind.TapPause) PauseSignal();
        _pauseTapped = false;
        MenuChanged?.Invoke(null);
    }

    private void TableLoop()
    {
        string? last = null;
        while (!_stop.IsCancellationRequested)
        {
            try
            {
                var key = TableWatcher.CurrentKey();
                if (key != last)
                {
                    last = key;
                    _tableKey = key;
                    _queue.Add(() => { engine.TableChanged(key, Now); Log.Write($"Table: {key}"); });
                }
            }
            catch (Exception e) { Log.Write($"Table: {e.Message}"); }
            _stop.Token.WaitHandle.WaitOne(2000);
        }
    }

    private void EngineLoop()
    {
        long nextProgramCheck = 0;
        while (!_stop.IsCancellationRequested)
        {
            try
            {
                if (_queue.TryTake(out var work, 50)) { work(); UpdateStatus(); }
                engine.Tick(Now);
                // Not queued: queued work publishes the state, and this changes none of it
                if (checkPrograms is not null && Now >= nextProgramCheck)
                {
                    nextProgramCheck = Now + 2000;
                    checkPrograms();
                }
            }
            catch (Exception e) { Log.Write($"Engine: {e}"); }
        }
        // Presses queued just before stopping still count
        while (_queue.TryTake(out var late))
        {
            try { late(); }
            catch (Exception e) { Log.Write($"Engine: {e}"); }
        }
        try { engine.Flush(); }
        catch (Exception e) { Log.Write($"Flush: {e}"); }
    }

    private void Queue(CabAction action) => _queue.Add(() => engine.Handle(action, Now));

    /// <summary>Changes the volume step on the engine thread (from the tray menu).</summary>
    public void SetVolumeStep(int step) => _queue.Add(() => engine.SetVolumeStep(step, Now));

    /// <summary>Runs window work on the engine thread (the only thread that touches the engine); gets the time.</summary>
    public void Run(Action<CabSoundEngine, long> work) => _queue.Add(() => work(engine, Now));

    /// <summary>Raised on the engine thread after every change (the window marshals it to the UI thread).</summary>
    public event Action<EngineState>? StateChanged;

    private void UpdateStatus()
    {
        var t = engine.Current;
        Status = $"{t.Name}: volume {t.Volume}, backbox {t.BackglassDb:+0;-0;0} dB, " +
                 $"front exciters {t.FrontDb:+0;-0;0} dB, rear exciters {t.RearDb:+0;-0;0} dB";
        StateChanged?.Invoke(engine.State);
    }

    private static void Guard(string name, Action loop)
    {
        try { loop(); }
        catch (Exception e) { Log.Write($"{name} thread stopped: {e}"); }
    }
}
