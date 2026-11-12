using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using CabSound.Core;

namespace CabSound.App;

/// <summary>
/// "Calibrate with a phone meter": a thin shell over <see cref="CalibrationWizard"/>. Shows the step's
/// text, takes the typed readings (Enter), and after every change plays what the wizard says through the
/// <see cref="CalibrationSession"/>. Closing by any route cancels (nothing saved), except after Apply.
/// </summary>
public sealed class CalibrationWizardWindow : Window
{
    private static readonly string[] StepNames =
        ["Prepare", "Loudness", "Backbox knob", "Rear exciter knob", "Fine trim", "Check", "Left / right check", "Done"];

    private readonly CalibrationSession _session;
    private readonly CalibrationWizard _wizard;
    private readonly TextBlock _title = new() { FontSize = 18, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 10) };
    private readonly TextBlock _instruction = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 12) };
    private readonly TextBlock _prompt = new() { FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) };
    private readonly TextBox _reading = new() { Width = 90 };
    private readonly StackPanel _readingRow = new() { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
    private readonly TextBlock _hint = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 12) };
    private readonly StackPanel _choices = new() { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
    private readonly VolumeRow _volume;
    private readonly Button _back = new() { Content = "Back", Width = 90, Margin = new Thickness(0, 0, 8, 0) };
    private readonly Button _next = new() { Content = "Next", Width = 90, Margin = new Thickness(0, 0, 8, 0) };
    private readonly Button _apply = new() { Content = "Apply", Width = 90, Margin = new Thickness(0, 0, 8, 0) };
    private readonly Button _limit = new() { Content = "Find the exciter limit…", Margin = new Thickness(0, 0, 8, 0) };
    private readonly Button _cancel = new() { Content = "Cancel", Width = 90 };   // not IsCancel: a stray Esc must not throw the readings away
    private bool _finished;   // closing after Apply or after the session stopped: no Cancel needed

    /// <summary>Set when the window closed through "Find the exciter limit…": the limit check should open next.</summary>
    public bool OpenLimitCheck { get; private set; }

    public CalibrationWizardWindow(CalibrationSession session, EngineState state)
    {
        _session = session;
        _wizard = new CalibrationWizard(state.Calibration);
        _volume = new VolumeRow(session);
        Title = "CabSound: calibrate with a phone meter";
        Width = 640;
        SizeToContent = SizeToContent.Height;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        _readingRow.Children.Add(_prompt);
        _readingRow.Children.Add(_reading);
        _readingRow.Children.Add(new TextBlock { Text = "dB, then Enter", Opacity = 0.7, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) });

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
        foreach (var b in new[] { _back, _next, _limit, _apply, _cancel }) buttons.Children.Add(b);

        var panel = new StackPanel { Margin = new Thickness(16) };
        foreach (var e in new UIElement[] { _title, _instruction, _readingRow, _hint, _choices, _volume, buttons }) panel.Children.Add(e);
        Content = panel;

        _reading.KeyDown += (_, e) => { if (e.Key == Key.Enter) { e.Handled = true; EnterReading(); } };
        _back.Click += (_, _) => { _wizard.Back(); Refresh(); };
        _next.Click += (_, _) => { _wizard.Next(); Refresh(); };
        _apply.Click += (_, _) => Apply(thenLimitCheck: false);
        _limit.Click += (_, _) => Apply(thenLimitCheck: true);
        _cancel.Click += (_, _) => Close();
        _session.Stopped += OnStopped;
        Loaded += (_, _) => Refresh();
    }

    protected override void OnClosed(EventArgs e)
    {
        _session.Stopped -= OnStopped;
        if (!_finished) _session.End(null);
        base.OnClosed(e);
    }

    /// <summary>Enter in the reading box: the typed reading; with an empty box, Next (when the step is done).</summary>
    private void EnterReading()
    {
        if (_reading.Text.Trim() == "" && _wizard.CanNext)
        {
            _wizard.Next();
            Refresh();
            return;
        }
        var accepted = _wizard.Enter(_reading.Text);
        if (accepted) _reading.Clear(); else _reading.SelectAll();
        Refresh(refused: !accepted);
    }

    private void Apply(bool thenLimitCheck)
    {
        // The readings are logged also when the old values are kept: they tell why the check failed
        foreach (var line in _wizard.LogLines) Log.Write($"Calibration wizard: {line}");
        if (_wizard.ToApply is { } values)
        {
            Log.Write($"Calibration wizard: wizard volume {_volume.Value}; applied backbox {values.Backglass}, front {values.Front}, rear {values.Rear}");
            OpenLimitCheck = thenLimitCheck;
        }
        else Log.Write($"Calibration wizard: wizard volume {_volume.Value}; nothing applied");
        _finished = true;
        _session.End(_wizard.ToApply);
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

    /// <summary>Shows the wizard's state and plays what it says. refused = the last typed entry was not accepted.</summary>
    private void Refresh(bool refused = false)
    {
        var done = _wizard.Step == WizardStep.Done;
        _title.Text = $"Step {(int)_wizard.Step + 1} of {StepNames.Length}: {StepNames[(int)_wizard.Step]}";
        _instruction.Text = _wizard.Instruction;

        var asking = _wizard.Prompt != "";
        _prompt.Text = _wizard.Prompt;
        _readingRow.Visibility = asking ? Visibility.Visible : Visibility.Collapsed;

        _hint.Text = _wizard.Hint ?? "";
        _hint.Visibility = string.IsNullOrEmpty(_wizard.Hint) ? Visibility.Collapsed : Visibility.Visible;
        if (refused) _hint.Foreground = Brushes.DarkOrange; else _hint.ClearValue(TextBlock.ForegroundProperty);

        _choices.Children.Clear();
        foreach (var choice in _wizard.Choices)
        {
            var button = new Button { Content = choice, Margin = new Thickness(0, 0, 8, 0) };
            button.Click += (_, _) => { _wizard.Choose(choice); Refresh(); };
            _choices.Children.Add(button);
        }
        _choices.Visibility = _wizard.Choices.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

        _back.IsEnabled = _wizard.CanBack;
        _next.IsEnabled = _wizard.CanNext;
        _next.Visibility = done ? Visibility.Collapsed : Visibility.Visible;
        _apply.Visibility = done ? Visibility.Visible : Visibility.Collapsed;
        _apply.Content = _wizard.ToApply is null ? "Close" : "Apply";
        _limit.Visibility = done && _wizard.ToApply is not null ? Visibility.Visible : Visibility.Collapsed;

        _session.Play(_wizard.Playing);
        if (asking) _reading.Focus();
    }
}

/// <summary>The calibration windows' volume slider: Windows volume while the window is open, starts at 10.</summary>
public sealed class VolumeRow : DockPanel
{
    private readonly Slider _slider = new() { Minimum = 0, Maximum = 100, Value = 10, SmallChange = 1, LargeChange = 5, IsSnapToTickEnabled = true, TickFrequency = 1 };
    private readonly TextBlock _text = new() { Width = 40, TextAlignment = TextAlignment.Right, VerticalAlignment = VerticalAlignment.Center };

    public int Value => (int)_slider.Value;

    public VolumeRow(CalibrationSession session)
    {
        var label = new TextBlock { Text = "Volume", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) };
        SetDock(label, Dock.Left);
        SetDock(_text, Dock.Right);
        Children.Add(label);
        Children.Add(_text);
        Children.Add(_slider);
        _text.Text = $"{Value}";
        _slider.ValueChanged += (_, _) =>
        {
            _text.Text = $"{Value}";
            session.SetVolume(Value);
        };
    }
}
