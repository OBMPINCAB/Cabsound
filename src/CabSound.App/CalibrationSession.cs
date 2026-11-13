using System;
using System.Threading.Tasks;
using System.Windows;
using CabSound.Core;
using CabSound.Platform;

namespace CabSound.App;

/// <summary>
/// What both calibration windows share: the start checks, calibration mode on and off, playing a
/// <see cref="CalibrationPlay"/> (trial levels to the engine, then the noise) and the volume slider.
/// UI thread only; the engine is reached through <see cref="Workers.Run"/>. One session at a time.
/// </summary>
public sealed class CalibrationSession(Workers workers, EngineState state) : IDisposable
{
    public const string TableStarted = "A table started, so the window was closed. Nothing was saved; the table has its normal levels.";

    private readonly NoisePlayer _player = new(state.SoundCardId, state.SoundCardName);
    private CalibrationPlay? _playing;
    private GroupLevels? _sampleTrial;   // the trial levels PlaySamples last wrote
    private bool _started, _ended, _seenCalibrating;

    /// <summary>A calibration window is open (only one of the two at a time).</summary>
    public static bool IsOpen { get; private set; }

    /// <summary>The window must close: a table started, or the noise could not play. The reason, for the owner.</summary>
    public event Action<string>? Stopped;

    /// <summary>null = a calibration window can open now; else the sentence to show.</summary>
    public static string? CannotStart(EngineState state)
    {
        if (IsOpen) return "A calibration or speaker check window is already open.";
        if (state.TableRunning) return "Close the table first: this needs the cabinet quiet.";
        if (state.SoundCardId is null || AudioDevice.Find(state.SoundCardId, state.SoundCardName) is not { } device)
            return "Sound card not found (Sound tab).";
        var status = EqApoCheck.Status(device.ID);
        return status == EqApoStatus.Active ? null : EqApoHealth.Warning(status) ?? "Equalizer APO isn't active on the sound card.";
    }

    /// <summary>Switches calibration mode on (on the engine thread, waited for). null = started; else why not.</summary>
    public string? Start()
    {
        if (IsOpen) return "A calibration or speaker check window is already open.";
        var begun = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        workers.Run((e, _) => begun.TrySetResult(e.BeginCalibration()));
        if (!begun.Task.Wait(TimeSpan.FromSeconds(5)))
        {
            // Never leave calibration mode on without a window: undo it whenever the engine gets to it
            workers.Run((e, now) => e.EndCalibration(null, Today, now));
            return "CabSound is busy. Try again in a moment.";
        }
        if (!begun.Task.Result) return "Close the table first: this needs the cabinet quiet.";

        _player.Failed += OnPlaybackFailed;
        _started = IsOpen = true;
        return null;
    }

    /// <summary>Writes the play's trial levels and starts its noise; null = silence. The same play again changes nothing.</summary>
    public void Play(CalibrationPlay? play)
    {
        if (!Active) return;
        if (play is null)
        {
            _player.Stop();
            _playing = null;
            return;
        }
        if (play.Equals(_playing)) return;

        _player.Stop();
        _playing = play;
        workers.Run((e, _) => e.SetCalibrationTrial(play.Trial, play.ExciterCut));
        var problem = _player.Play((rate, channels) =>
            (play.LowNoise ? BandNoise.Low(rate, channels, play.Channels) : BandNoise.Level(rate, channels, play.Channels)).Read);
        if (problem is not null) Fail($"The noise can't play: {problem}.");
    }

    /// <summary>
    /// Speaker check: writes these trial levels (calibration mode's own low cuts) and starts this sample
    /// source; null = silence. Always restarts. source gets the card's sample rate and channel count.
    /// </summary>
    public void PlaySamples(GroupLevels trial, Func<int, int, Func<float[], int, int, int>>? source)
    {
        if (!Active) return;
        _player.Stop();
        _playing = null;
        if (source is null) return;

        // Only when they change: every write makes Equalizer APO reload the file
        if (trial != _sampleTrial) workers.Run((e, _) => e.SetCalibrationTrial(trial, null));
        _sampleTrial = trial;
        if (_player.Play(source) is { } problem) Fail($"The test sound can't play: {problem}.");
    }

    /// <summary>Stores a finished speaker check's one-line verdict (shown on the Sound tab).</summary>
    public void SaveSpeakerCheck(string summary)
    {
        if (Active) workers.Run((e, now) => e.SaveSpeakerCheck(summary, Today, now));
    }

    /// <summary>The speaker check's fix: the jack swap setting, with an undo point; the check file follows at once.</summary>
    public void SetJackSwap(bool on)
    {
        if (Active) workers.Run((e, now) => { e.SaveSettingsUndoPoint(); e.SetSound(e.State.Sound with { JacksSwapped = on }, now); });
    }

    /// <summary>The window's volume slider (Windows volume, 0..100).</summary>
    public void SetVolume(int percent)
    {
        if (Active) workers.Run((e, _) => e.SetCalibrationVolume(percent));
    }

    /// <summary>
    /// Stops the noise and leaves calibration mode. apply = the calibration to save (CabSound.json is
    /// backed up first); null = nothing is saved.
    /// </summary>
    public void End(GroupLevels? apply)
    {
        if (!Active) return;
        _ended = true;
        IsOpen = false;
        _player.Stop();
        if (apply is not null) Backup();
        workers.Run((e, now) => e.EndCalibration(apply, Today, now));
    }

    /// <summary>Stores the limit check's result (only the rattle warning uses it).</summary>
    public void SaveExciterLimit(int? cut)
    {
        if (Active) workers.Run((e, now) => e.SaveExciterLimit(cut, Today, now));
    }

    /// <summary>Every engine state, from the Calibration tab: calibration mode ended by the engine = a table started.</summary>
    public void OnState(EngineState s)
    {
        if (!Active) return;
        // States from before calibration mode began may still arrive: wait for the first one inside it
        if (s.Calibrating) _seenCalibrating = true;
        else if (_seenCalibrating) Fail(TableStarted);
    }

    public void Dispose()
    {
        End(null);
        _player.Failed -= OnPlaybackFailed;
        _player.Dispose();
    }

    private bool Active => _started && !_ended;

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.Now);

    private void OnPlaybackFailed(string reason) =>
        Application.Current.Dispatcher.BeginInvoke(() => Fail($"The noise stopped: {reason}."));

    private void Fail(string reason)
    {
        if (!Active) return;
        Log.Write($"Calibration stopped: {reason}");
        End(null);
        Stopped?.Invoke(reason);
    }

    private static void Backup()
    {
        try
        {
            Log.Write($"Calibration: backup {SafeFileWriter.Backup(Paths.DataFile, Paths.Backups, DateTime.Now)}");
        }
        catch (Exception e)
        {
            // Nothing saved yet (first run) or the folder can't be written: the undo point still holds the old values
            Log.Write($"Calibration: backup of {Paths.DataFile} failed: {e.Message}");
        }
    }
}
