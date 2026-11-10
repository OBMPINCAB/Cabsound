using CabSound.Core;
using Xunit;

namespace CabSound.Core.Tests;

public class CabSoundIncludeFileTests
{
    [Fact]
    public void Build_WritesAllFourGroupsIncludingSub()
    {
        var text = CabSoundIncludeFile.Build(new TableLevel("VP.X", 100, 66, -3, -4, -5, SubDb: -2));

        Assert.Contains("Channel: L R\r\nPreamp: -3 DB\r\n", text);
        Assert.Contains("Channel: RL RR\r\nPreamp: -4 DB\r\n", text);
        Assert.Contains("Channel: SL SR\r\nPreamp: -5 DB\r\n", text);
        Assert.Contains("Channel: SUB\r\nPreamp: -2 DB\r\n", text);
    }

    [Fact]
    public void Build_NoBoosts_NeedsNoHeadroom()
    {
        var text = CabSoundIncludeFile.Build(new TableLevel("VP.X", 100, 66, -10, 0, 0));

        Assert.DoesNotContain("Channel: all", text);
    }

    [Fact]
    public void Build_Boosts_AreOffsetSoNothingGoesAboveZero()
    {
        // Your typical PinVol table: backbox -10, exciters +10
        var text = CabSoundIncludeFile.Build(new TableLevel("VP.X", 100, 66, -10, 10, 10));

        Assert.Contains("Channel: L R\r\nPreamp: -20 DB\r\n", text);
        Assert.Contains("Channel: RL RR\r\nPreamp: 0 DB\r\n", text);
        Assert.Contains("Channel: SL SR\r\nPreamp: 0 DB\r\n", text);
        Assert.Contains("Channel: SUB\r\nPreamp: -10 DB\r\n", text);
    }

    [Fact]
    public void Build_KeepsBalanceBetweenGroups()
    {
        var t = new TableLevel("VP.X", 100, 66, -6, 4, 2, SubDb: 1);
        var levels = CabSoundIncludeFile.AppliedLevels(t);

        Assert.Equal(4 - (-6), levels.Rear - levels.Backglass);
        Assert.Equal(4 - 2, levels.Rear - levels.Front);
        Assert.Equal(4 - 1, levels.Rear - levels.Sub);
        Assert.Equal(0, new[] { levels.Backglass, levels.Rear, levels.Front, levels.Sub }.Max());
    }

    [Fact]
    public void Build_HasDoNotEditHeaderAndPostMixStage()
    {
        var lines = CabSoundIncludeFile.Build(new TableLevel("VP.X", 100, 66, 0, 0, 0)).Split("\r\n");

        Assert.Contains("do not edit", lines[0]);
        Assert.Equal("Stage: post-mix", lines[1]);
    }
}
