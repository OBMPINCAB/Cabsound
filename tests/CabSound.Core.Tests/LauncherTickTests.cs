using CabSound.Core;
using Xunit;

namespace CabSound.Core.Tests;

public class LauncherTickTests
{
    const int Rate = 48000, Channels = 8;

    static float[] Read(LauncherTick tick, int frames)
    {
        var buf = new float[frames * Channels];
        Assert.Equal(buf.Length, tick.Read(buf, 0, buf.Length));
        return buf;
    }

    static float Peak(float[] buf, int ch, int from = 0, int to = int.MaxValue)
    {
        var frames = Math.Min(buf.Length / Channels, to);
        var peak = 0f;
        for (var f = from; f < frames; f++) peak = Math.Max(peak, Math.Abs(buf[f * Channels + ch]));
        return peak;
    }

    [Fact]
    public void Idle_IsSilent()
    {
        var buf = Read(new LauncherTick(Rate, Channels, -24), Rate);
        Assert.All(buf, s => Assert.Equal(0f, s));
    }

    [Theory]
    [InlineData(Speaker.FrontLeft, 4)]
    [InlineData(Speaker.FrontRight, 5)]
    public void Trigger_PlaysOnlyItsChannel_ForAbout12ms(Speaker speaker, int channel)
    {
        var tick = new LauncherTick(Rate, Channels, -24);
        tick.Trigger(speaker);
        var buf = Read(tick, Rate);

        Assert.True(Peak(buf, channel) > 0f);
        for (var ch = 0; ch < Channels; ch++)
            if (ch != channel) Assert.Equal(0f, Peak(buf, ch));
        Assert.Equal(0f, Peak(buf, channel, from: (int)(0.013 * Rate)));
    }

    [Fact]
    public void Peak_NeverAboveLevel()
    {
        var tick = new LauncherTick(Rate, Channels, -24);
        tick.Trigger(Speaker.FrontLeft);
        var peak = Peak(Read(tick, Rate), 4);
        var level = Math.Pow(10, -24 / 20.0);
        Assert.True(peak <= level + 1e-6, $"peak {peak}");
        Assert.True(peak > 0.5 * level, $"peak {peak}");
    }

    [Fact]
    public void TriggerAgainMidTick_Restarts()
    {
        var tick = new LauncherTick(Rate, Channels, -24);
        tick.Trigger(Speaker.FrontLeft);
        Read(tick, 240);
        tick.Trigger(Speaker.FrontLeft);
        var buf = Read(tick, Rate);

        // The first tick would end 336 frames into this read; the restarted one plays to ~576
        Assert.True(Peak(buf, 4, from: 400, to: 576) > 0f, "restart should still play past the first tick's end");
        Assert.Equal(0f, Peak(buf, 4, from: 625));
        Assert.True(Peak(buf, 4) <= Math.Pow(10, -24 / 20.0) + 1e-6);
    }

    [Fact]
    public void LevelAboveMax_Throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new LauncherTick(Rate, Channels, -3));

    [Fact]
    public void LevelChoices_IncludeDefault() =>
        Assert.Contains(LauncherTick.DefaultDb, LauncherTick.LevelChoices);
}
