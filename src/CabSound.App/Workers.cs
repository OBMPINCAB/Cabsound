using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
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
public sealed class Workers(CabSoundEngine engine)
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

    private void InputLoop()
    {
        // PinVol's keys (PinOne sends them for its buttons). The hook only queues; this thread decides.
        var presses = new ButtonPresses(ControlLayouts.PinVolKeys(), 2000);
        var keys = new ConcurrentQueue<(int Vk, bool Down)>();
        using var keyboard = new KeyboardWatcher
        {
            // Volume keys are CabSound's: otherwise Windows changes the volume as well
            HoldBack = (vk, _) => ControlLayouts.IsVolumeKey(vk),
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
                    var input = InputId.Key(k.Vk);
                    foreach (var a in k.Down ? presses.Down(input, Now) : presses.Up(input, Now)) Queue(a);
                }
                foreach (var a in presses.Tick(Now)) Queue(a);
            }
            catch (Exception e) { Log.Write($"Input: {e.Message}"); }
            Thread.Sleep(20);
        }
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
                    _queue.Add(() => { engine.TableChanged(key, Now); Log.Write($"Table: {key}"); });
                }
            }
            catch (Exception e) { Log.Write($"Table: {e.Message}"); }
            _stop.Token.WaitHandle.WaitOne(2000);
        }
    }

    private void EngineLoop()
    {
        while (!_stop.IsCancellationRequested)
        {
            try
            {
                if (_queue.TryTake(out var work, 50)) { work(); UpdateStatus(); }
                engine.Tick(Now);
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
