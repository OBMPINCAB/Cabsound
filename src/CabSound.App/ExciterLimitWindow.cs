using System;
using System.Windows;
using System.Windows.Controls;
using CabSound.Core;

namespace CabSound.App;

/// <summary>
/// "Find the exciter limit": a thin shell over <see cref="ExciterLimitCheck"/>. By ear: Clean / Rattle per
/// low-cut step, front pair then rear pair. Save stores the limit (only the rattle warning uses it); the
/// calibration itself is never changed here. Closing by any other route stores nothing.
/// </summary>
public sealed class ExciterLimitWindow : Window
{
    private readonly CalibrationSession _session;
    private readonly ExciterLimitCheck _check;
    private readonly TextBlock _title = new() { FontSize = 18, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 10) };
    private readonly TextBlock _result = new() { FontSize = 16, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 12) };
    private readonly TextBlock _instruction = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 12) };
    private readonly TextBlock _cut = new() { FontSize = 16, Margin = new Thickness(0, 0, 0, 12) };
    private readonly StackPanel _judge = new() { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
    private readonly Button _next = new() { Content = "Next", Width = 90, Margin = new Thickness(0, 0, 8, 0) };
    private readonly Button _save = new() { Content = "Save", Width = 90, Margin = new Thickness(0, 0, 8, 0) };
    private bool _finished;   // closing after Save or after the session stopped

    public ExciterLimitWindow(CalibrationSession session, EngineState state)
    {
        _session = session;
        _check = new ExciterLimitCheck(state.Calibration, state.BoostLimitDb);
        Title = "CabSound: find the exciter limit";
        Width = 640;
        SizeToContent = SizeToContent.Height;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        _judge.Children.Add(Judge("Clean", _check.Clean));
        _judge.Children.Add(Judge("Rattle", _check.Rattle));
        var again = new Button { Content = "Play again", Margin = new Thickness(0, 0, 8, 0) };
        again.Click += (_, _) => { _session.Play(null); _session.Play(_check.Playing); };
        _judge.Children.Add(again);

        var cancel = new Button { Content = "Cancel", Width = 90 };   // not IsCancel: a stray Esc must not end the check
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
        foreach (var b in new[] { _next, _save, cancel }) buttons.Children.Add(b);

        var panel = new StackPanel { Margin = new Thickness(16) };
        foreach (var e in new UIElement[] { _title, _result, _instruction, _cut, _judge, new VolumeRow(session), buttons }) panel.Children.Add(e);
        Content = panel;

        _next.Click += (_, _) => { _check.Next(); Refresh(); };
        _save.Click += (_, _) => Save();
        cancel.Click += (_, _) => Close();
        _session.Stopped += OnStopped;
        Loaded += (_, _) => Refresh();
    }

    protected override void OnClosed(EventArgs e)
    {
        _session.Stopped -= OnStopped;
        if (!_finished) _session.End(null);
        base.OnClosed(e);
    }

    private Button Judge(string text, Action verdict)
    {
        var button = new Button { Content = text, Width = 90, Margin = new Thickness(0, 0, 8, 0) };
        button.Click += (_, _) => { verdict(); Refresh(); };
        return button;
    }

    private void Save()
    {
        Log.Write($"Exciter limit check: {_check.ResultText}");
        _session.SaveExciterLimit(_check.CabinetLimit);
        _finished = true;
        _session.End(null);   // the calibration itself is not changed
        Close();
    }

    private void OnStopped(string reason)
    {
        var owner = Owner;
        _finished = true;
        Close();
        if (owner is { IsVisible: true }) MessageBox.Show(owner, reason, "CabSound", MessageBoxButton.OK, MessageBoxImage.Warning);
        else MessageBox.Show(reason, "CabSound", MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    private void Refresh()
    {
        var judging = _check.Step is LimitStep.Front or LimitStep.Rear;
        var result = _check.Step == LimitStep.Result;
        _title.Text = _check.Step switch
        {
            LimitStep.Prepare => "Step 1 of 4: Prepare",
            LimitStep.Front => "Step 2 of 4: Front exciters",
            LimitStep.Rear => "Step 3 of 4: Rear exciters",
            _ => "Step 4 of 4: Result",
        };
        _result.Text = result ? _check.ResultText : "";
        _result.Visibility = result ? Visibility.Visible : Visibility.Collapsed;
        _instruction.Text = _check.Instruction;
        _cut.Text = judging ? $"Exciter low cut now: {LowCutChoices.CabinetLabel(_check.Cut)}" : "";
        _cut.Visibility = _judge.Visibility = judging ? Visibility.Visible : Visibility.Collapsed;
        _next.Visibility = _check.Step == LimitStep.Prepare ? Visibility.Visible : Visibility.Collapsed;
        _save.Visibility = result ? Visibility.Visible : Visibility.Collapsed;

        _session.Play(_check.Playing);
    }
}
