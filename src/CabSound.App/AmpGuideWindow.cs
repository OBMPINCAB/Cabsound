using System.Windows;
using System.Windows.Controls;
using CabSound.Core;

namespace CabSound.App;

/// <summary>
/// "Re-balance the amp": the numbered steps of AmpGuide (by ear, text only). Not modal, so the owner
/// can keep it open while a table plays. intro = an extra first line (shown once after the presets update).
/// </summary>
public sealed class AmpGuideWindow : Window
{
    public AmpGuideWindow(GroupLevels calibration, string? intro = null)
    {
        Title = "CabSound: re-balance the amp";
        Width = 640;
        SizeToContent = SizeToContent.Height;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        var panel = new StackPanel { Margin = new Thickness(16) };
        if (intro is not null)
            panel.Children.Add(new TextBlock { Text = intro, TextWrapping = TextWrapping.Wrap, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 12) });
        panel.Children.Add(new TextBlock
        {
            Text = "The amp's knobs, left to right: Master · Speaker · Back volume · Front volume · Shaker volume · Shaker freq · Sub volume · Sub freq.",
            TextWrapping = TextWrapping.Wrap, Opacity = 0.7, Margin = new Thickness(0, 0, 0, 12),
        });

        var steps = AmpGuide.Steps(calibration);
        for (var i = 0; i < steps.Count; i++)
            panel.Children.Add(new TextBlock { Text = $"{i + 1}.  {steps[i]}", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10) });

        var close = new Button { Content = "Close", IsCancel = true, IsDefault = true, Width = 90, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 6, 0, 0) };
        close.Click += (_, _) => Close();
        panel.Children.Add(close);
        Content = panel;
    }
}
