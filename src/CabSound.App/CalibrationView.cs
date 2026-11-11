using System;
using System.Windows;
using System.Windows.Controls;
using CabSound.Core;

namespace CabSound.App;

/// <summary>Calibration tab: the cabinet-wide trim per group (-30..+10 dB) and the headroom it causes.</summary>
public sealed class CalibrationView : StackPanel
{
    private const int Min = -30, Max = 10;
    private readonly Workers _workers;
    private readonly LevelSlider _backbox = new("Backbox", decibels: true);
    private readonly LevelSlider _front = new("Front exciters", decibels: true);
    private readonly LevelSlider _rear = new("Rear exciters", decibels: true);
    private readonly TextBlock _headroom = new() { FontSize = 16, Margin = new Thickness(0, 12, 0, 4) };
    private readonly TextBlock _written = new() { Opacity = 0.7 };
    private EngineState? _state;

    public CalibrationView(Workers workers)
    {
        _workers = workers;
        Margin = new Thickness(16);
        Children.Add(new TextBlock
        {
            Text = "Balance the cabinet on the amp knobs first; use this for the rest. The loudest group sets the headroom for all.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 12),
        });
        foreach (UIElement e in new UIElement[] { _backbox, _front, _rear, _headroom, _written }) Children.Add(e);

        Edit(_backbox, (c, v) => c with { Backglass = v });
        Edit(_front, (c, v) => c with { Front = v });
        Edit(_rear, (c, v) => c with { Rear = v });
    }

    private void Edit(LevelSlider slider, Func<GroupLevels, int, GroupLevels> change)
    {
        slider.GestureStarted += () => _workers.Run((e, _) => e.SaveUndoPoint());
        slider.Changed += v => { if (_state is { } s) _workers.Run((e, now) => e.SetCalibration(change(s.Calibration, v), now)); };
    }

    public void ShowState(EngineState s)
    {
        _state = s;
        _backbox.Show(s.Calibration.Backglass, Min, Max, "");
        _front.Show(s.Calibration.Front, Min, Max, "");
        _rear.Show(s.Calibration.Rear, Min, Max, "");
        _headroom.Text = $"Headroom: {s.HeadroomDb} dB (largest calibration + boost limit {s.BoostLimitDb} dB)";
        _written.Text = $"Written now for {TableSearch.DisplayName(s.Table)}: backbox {s.Applied.Backglass} dB · " +
                        $"front {s.Applied.Front} dB · rear {s.Applied.Rear} dB";
    }
}
