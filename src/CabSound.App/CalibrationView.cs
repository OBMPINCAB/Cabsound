using System;
using System.Windows;
using System.Windows.Controls;
using CabSound.Core;

namespace CabSound.App;

/// <summary>
/// Calibration tab: the phone-meter wizard, and under it the cabinet-wide trim per group (-30..+10 dB) for
/// hand changes, with the headroom it causes.
/// </summary>
public sealed class CalibrationView : StackPanel
{
    private const int Min = -30, Max = 10;
    private readonly Workers _workers;
    private readonly LevelSlider _backbox = new("Backbox", decibels: true);
    private readonly LevelSlider _front = new("Front exciters", decibels: true);
    private readonly LevelSlider _rear = new("Rear exciters", decibels: true);
    private readonly TextBlock _headroom = new() { FontSize = 16, Margin = new Thickness(0, 12, 0, 4) };
    private readonly TextBlock _written = new() { Opacity = 0.7 };
    private readonly TextBlock _calibrated = new() { Opacity = 0.7, Margin = new Thickness(0, 8, 0, 0) };
    private readonly TextBlock _limit = new() { Opacity = 0.7 };
    private EngineState? _state;
    private CalibrationSession? _session;
    private bool _limitCheckNext;   // the wizard closed through "Find the exciter limit…": open it once the calibration is applied

    public CalibrationView(Workers workers)
    {
        _workers = workers;
        Margin = new Thickness(16);

        var wizard = new Button { Content = "Calibrate with a phone meter…", Margin = new Thickness(0, 0, 8, 0) };
        wizard.Click += (_, _) => OpenWizard();
        var buttons = new StackPanel { Orientation = Orientation.Horizontal };
        buttons.Children.Add(wizard);
        var limit = new Button { Content = "Find the exciter limit…" };
        limit.Click += (_, _) => OpenLimitCheck();
        buttons.Children.Add(limit);
        Children.Add(buttons);
        Children.Add(_calibrated);
        Children.Add(_limit);

        Children.Add(new TextBlock
        {
            Text = "Balance the cabinet on the amp knobs first; use this for the rest. The loudest group sets the headroom for all.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 16, 0, 12),
        });
        foreach (UIElement e in new UIElement[] { _backbox, _front, _rear, _headroom, _written }) Children.Add(e);

        Edit(_backbox, SsfGroup.Backglass);
        Edit(_front, SsfGroup.Front);
        Edit(_rear, SsfGroup.Rear);
    }

    private void Edit(LevelSlider slider, SsfGroup group)
    {
        slider.GestureStarted += () => _workers.Run((e, _) => e.SaveSettingsUndoPoint());
        slider.Changed += v => _workers.Run((e, now) => e.SetCalibrationGroup(group, v, now));
    }

    public void ShowState(EngineState s)
    {
        _state = s;
        _session?.OnState(s);
        _backbox.Show(s.Calibration.Backglass, Min, Max, "");
        _front.Show(s.Calibration.Front, Min, Max, "");
        _rear.Show(s.Calibration.Rear, Min, Max, "");
        _headroom.Text = $"Headroom: {s.HeadroomDb} dB (largest calibration + boost limit {s.BoostLimitDb} dB)";
        _written.Text = s.Calibrating
            ? "A calibration window is open: trial levels are written, level keys are off."
            : $"Written now for {TableSearch.DisplayName(s.Table)}: backbox {s.Applied.Backglass} dB · " +
              $"front {s.Applied.Front} dB · rear {s.Applied.Rear} dB";
        _calibrated.Text = s.CalibratedOn is null
            ? "Not calibrated with a meter yet"
            : $"Calibrated with a phone meter on {s.CalibratedOn}{(s.CalibrationChangedByHand ? " (changed by hand since)" : "")}";
        _limit.Text = s.ExciterLimit is { } limit
            ? $"Lowest clean exciter cut: {LowCutChoices.CabinetLabel(limit.Cut)} ({limit.MeasuredOn})"
            : "Exciter limit not measured yet";

        // After the wizard's "Find the exciter limit…": this state is the first one outside calibration mode,
        // so it holds the calibration just applied
        if (_limitCheckNext && !s.Calibrating)
        {
            _limitCheckNext = false;
            OpenLimitCheck();
        }
    }

    private void OpenLimitCheck()
    {
        if (StartSession() is not { } started) return;
        var window = new ExciterLimitWindow(started.Session, started.State, SavePlace) { Owner = Window.GetWindow(this) };
        window.Closed += (_, _) => EndSession(started.Session);
        window.Show();
    }

    private void OpenWizard()
    {
        if (StartSession() is not { } started) return;
        var window = new CalibrationWizardWindow(started.Session, started.State, SavePlace) { Owner = Window.GetWindow(this) };
        window.Closed += (_, _) =>
        {
            EndSession(started.Session);
            _limitCheckNext = window.OpenLimitCheck;
        };
        window.Show();
    }

    /// <summary>The start checks, then calibration mode on. null = not started (the owner was told why).</summary>
    private void SavePlace(ToolWindowPlace place) => _workers.Run((e, now) => e.SaveToolWindowPlace(place, now));

    private (CalibrationSession Session, EngineState State)? StartSession()
    {
        if (_state is not { } s) return null;
        var session = new CalibrationSession(_workers, s);
        if ((CalibrationSession.CannotStart(s) ?? session.Start()) is { } why)
        {
            session.Dispose();
            MessageBox.Show(Window.GetWindow(this), why, "CabSound", MessageBoxButton.OK, MessageBoxImage.Information);
            return null;
        }
        _session = session;
        return (session, s);
    }

    private void EndSession(CalibrationSession session)
    {
        session.Dispose();
        if (_session == session) _session = null;
    }
}
