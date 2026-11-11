using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using CabSound.Core;
using CabSound.Platform;

namespace CabSound.App;

/// <summary>
/// Sound tab: the cabinet-wide settings CabSound writes into CabSound.txt (low cut, 250 Hz dip, jack swap),
/// and the sound card output the table volume is set on.
/// </summary>
public sealed class SoundView : StackPanel
{
    private readonly Workers _workers;
    private readonly RadioButton _original = new() { Content = "Original: two 90 Hz cuts on backbox and exciters (as before CabSound)", GroupName = "LowCut" };
    private readonly RadioButton _gentle = new() { Content = "Gentle: backbox 40 Hz, exciters 60 Hz (more sub and shaker; listen for exciter rattle)", GroupName = "LowCut" };
    private readonly CheckBox _dip = new() { Content = "250 Hz dip (−2 dB) on backbox and exciters", Margin = new Thickness(0, 16, 0, 0) };
    private readonly CheckBox _swap = new() { Content = "Side and Rear jacks are swapped by the Windows driver (swap them back)", Margin = new Thickness(0, 8, 0, 0) };
    private readonly ComboBox _card = new() { MinWidth = 360, HorizontalAlignment = HorizontalAlignment.Left };
    private readonly TextBlock _cardNote = new() { TextWrapping = TextWrapping.Wrap, Opacity = 0.7, Margin = new Thickness(0, 4, 0, 0) };
    private List<(string Id, string Name)> _outputs = [];
    private EngineState? _state;
    private bool _showing;

    public SoundView(Workers workers)
    {
        _workers = workers;
        Margin = new Thickness(16);
        Children.Add(new TextBlock
        {
            Text = "Cabinet-wide sound settings. A table can have its own low cut on the Now Playing and Tables tabs; " +
                   "tables on \"Cabinet default\" follow the choice here.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 12),
        });
        Children.Add(new TextBlock { Text = "Low cut", FontSize = 16, Margin = new Thickness(0, 0, 0, 6) });
        foreach (UIElement e in new UIElement[] { _original, _gentle, _dip, _swap }) Children.Add(e);
        Children.Add(new TextBlock
        {
            Text = "After changing the jack swap, run the Probe voice check: each channel must come from the right place.",
            TextWrapping = TextWrapping.Wrap, Opacity = 0.7, Margin = new Thickness(0, 4, 0, 0),
        });

        Children.Add(new TextBlock { Text = "Sound card", FontSize = 16, Margin = new Thickness(0, 20, 0, 6) });
        Children.Add(_card);
        Children.Add(_cardNote);
        _card.DropDownOpened += (_, _) => ShowCards();   // outputs come and go (USB, HDMI)
        _card.SelectionChanged += (_, _) => PickCard();

        _original.Checked += (_, _) => Change(s => s with { LowCut = LowCutMode.Original });
        _gentle.Checked += (_, _) => Change(s => s with { LowCut = LowCutMode.Gentle });
        _dip.Click += (_, _) => { var on = _dip.IsChecked == true; Change(s => s with { Dip250 = on }); };
        _swap.Click += (_, _) => { var on = _swap.IsChecked == true; Change(s => s with { JacksSwapped = on }); };
    }

    /// <summary>One setting changed in the window, applied to the settings as they are on the engine thread.</summary>
    private void Change(Func<SoundSettings, SoundSettings> change)
    {
        if (_showing || _state is null) return;
        _workers.Run((e, now) => { e.SaveSettingsUndoPoint(); e.SetSound(change(e.State.Sound), now); });
    }

    public void ShowState(EngineState s)
    {
        _state = s;
        _showing = true;
        _original.IsChecked = s.Sound.LowCut == LowCutMode.Original;
        _gentle.IsChecked = s.Sound.LowCut == LowCutMode.Gentle;
        _dip.IsChecked = s.Sound.Dip250;
        _swap.IsChecked = s.Sound.JacksSwapped;
        _showing = false;
        // Not on every state change (each key press sends one): only the first time and when the card changed
        if (_outputs.Count == 0 || _outputs.FindIndex(o => o.Id == s.SoundCardId) != _card.SelectedIndex) ShowCards();
    }

    /// <summary>Lists Windows' outputs with the saved card selected (nothing selected = the saved card is gone).</summary>
    private void ShowCards()
    {
        _showing = true;
        try { _outputs = AudioDevice.Outputs(); }
        catch (Exception e) { Log.Write($"Listing sound cards failed: {e.Message}"); _outputs = []; }
        _card.Items.Clear();
        foreach (var (_, name) in _outputs) _card.Items.Add(name);
        _card.SelectedIndex = _outputs.FindIndex(o => o.Id == _state?.SoundCardId);
        _cardNote.Text = _card.SelectedIndex < 0
            ? "The saved sound card isn't connected: table volume won't change. Pick the output the cabinet's amp is on."
            : "Table volume is set on this output. After changing it, run the Probe voice check.";
        _showing = false;
    }

    private void PickCard()
    {
        if (_showing || _card.SelectedIndex < 0) return;
        var (id, name) = _outputs[_card.SelectedIndex];
        _workers.Run((e, now) => e.SetSoundCard(id, SoundCardChoice.NameHint(name), now));
    }
}
