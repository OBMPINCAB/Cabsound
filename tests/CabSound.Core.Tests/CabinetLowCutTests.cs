using CabSound.Core;
using Xunit;

namespace CabSound.Core.Tests;

/// <summary>
/// Cabinet-wide low cut per group. On this cabinet the amp builds the sub from the backbox channels and
/// the shaker from the exciter channels, so these two cuts are the sub and shaker controls.
/// </summary>
public class CabinetLowCutTests
{
    private static readonly SoundSettings Original = new();
    private static readonly SoundSettings Gentle = new(LowCutMode.Gentle);

    [Fact]
    public void Cabinet_WithoutAnOwnCut_FollowsThePreset()
    {
        Assert.Null(LowCutChoices.Cabinet(Original, LowCutGroup.Backbox)); // null = the two original 90 Hz cuts
        Assert.Null(LowCutChoices.Cabinet(Original, LowCutGroup.Exciters));
        Assert.Equal(40, LowCutChoices.Cabinet(Gentle, LowCutGroup.Backbox));
        Assert.Equal(60, LowCutChoices.Cabinet(Gentle, LowCutGroup.Exciters));
    }

    [Fact]
    public void SetCabinet_ChangesOnlyThatGroup()
    {
        var s = LowCutChoices.SetCabinet(Original, LowCutGroup.Backbox, 40);

        Assert.Equal(40, LowCutChoices.Cabinet(s, LowCutGroup.Backbox));
        Assert.Null(LowCutChoices.Cabinet(s, LowCutGroup.Exciters));
    }

    [Fact]
    public void SetCabinet_FromTheGentlePreset_KeepsTheOtherGroupAsItSounds()
    {
        var s = LowCutChoices.SetCabinet(Gentle, LowCutGroup.Backbox, null); // backbox back to the original cuts

        Assert.Null(LowCutChoices.Cabinet(s, LowCutGroup.Backbox));
        Assert.Equal(60, LowCutChoices.Cabinet(s, LowCutGroup.Exciters));
    }

    [Fact]
    public void SetCabinet_Off_IsKept()
    {
        var s = LowCutChoices.SetCabinet(Original, LowCutGroup.Exciters, 0);

        Assert.Equal(0, LowCutChoices.Cabinet(s, LowCutGroup.Exciters));
        Assert.Empty(EqApoFile.LowCuts(s, LowCutGroup.Exciters, null));
    }

    [Fact]
    public void LowCuts_TableChoiceWins_ThenTheCabinetCut_ThenThePreset()
    {
        var s = LowCutChoices.SetCabinet(Original, LowCutGroup.Backbox, 60);

        Assert.Equal([120], EqApoFile.LowCuts(s, LowCutGroup.Backbox, 120));
        Assert.Empty(EqApoFile.LowCuts(s, LowCutGroup.Backbox, 0));
        Assert.Equal([60], EqApoFile.LowCuts(s, LowCutGroup.Backbox, null));
        Assert.Equal([90, 90], EqApoFile.LowCuts(s, LowCutGroup.Exciters, null));
        Assert.Equal([40], EqApoFile.LowCuts(Gentle, LowCutGroup.Backbox, null));
    }

    [Fact]
    public void Build_WritesTheCabinetCutsPerGroup()
    {
        var s = LowCutChoices.SetCabinet(LowCutChoices.SetCabinet(Original, LowCutGroup.Backbox, 40), LowCutGroup.Exciters, 120);

        var text = EqApoFile.Build(new TableLevel("VP.X", 100, 66, 0, 0, 0), new GroupLevels(0, 0, 0, 0), s, false, 0);

        Assert.Contains("Channel: L R\r\nFilter: ON HP Fc 40 Hz\r\n", text);
        Assert.Contains("Channel: RL RR\r\nFilter: ON HP Fc 120 Hz\r\n", text);
        Assert.Contains("Channel: SL SR\r\nFilter: ON HP Fc 120 Hz\r\n", text);
    }

    [Theory]
    [InlineData(null, "Two 90 Hz cuts (original)")]
    [InlineData(0, "Off")]
    [InlineData(60, "60 Hz")]
    public void CabinetLabel_IsPlainWords(int? value, string expected) => Assert.Equal(expected, LowCutChoices.CabinetLabel(value));

    [Fact]
    public void CabinetChoices_GoFromLeastToMostBass()
    {
        Assert.Equal([null, 150, 120, 90, 60, 50, 40, 0], LowCutChoices.CabinetChoices);
    }

    [Fact]
    public void Build_WritesACabinetCutThatTablesCannotPick()
    {
        var s = LowCutChoices.SetCabinet(LowCutChoices.SetCabinet(Original, LowCutGroup.Backbox, 150), LowCutGroup.Exciters, 50);

        var text = EqApoFile.Build(new TableLevel("VP.X", 100, 66, 0, 0, 0), new GroupLevels(0, 0, 0, 0), s, false, 0);

        Assert.Contains("Channel: L R\r\nFilter: ON HP Fc 150 Hz\r\n", text);
        Assert.Contains("Channel: RL RR\r\nFilter: ON HP Fc 50 Hz\r\n", text);
        Assert.True(LowCutChoices.IsRisky(s, LowCutGroup.Exciters, null)); // 50 Hz is under 60
    }

    [Fact]
    public void DefaultLabel_SaysWhatTheCabinetDefaultIsRightNow()
    {
        Assert.Equal("Cabinet default (2× 90 Hz)", LowCutChoices.DefaultLabel(Original, LowCutGroup.Exciters));
        Assert.Equal("Cabinet default (40 Hz)", LowCutChoices.DefaultLabel(Gentle, LowCutGroup.Backbox));
        Assert.Equal("Cabinet default (Off)", LowCutChoices.DefaultLabel(LowCutChoices.SetCabinet(Original, LowCutGroup.Backbox, 0), LowCutGroup.Backbox));
    }

    [Fact]
    public void TableLabel_OwnCutIsTheCut_NoOwnCutSaysTheDefault()
    {
        Assert.Equal("60 Hz", LowCutChoices.TableLabel(Original, LowCutGroup.Exciters, 60));
        Assert.Equal("Off", LowCutChoices.TableLabel(Gentle, LowCutGroup.Exciters, 0));
        Assert.Equal("Cabinet default (60 Hz)", LowCutChoices.TableLabel(Gentle, LowCutGroup.Exciters, null));
    }

    [Fact]
    public void IsRisky_ATableOnTheCabinetDefault_FollowsTheCabinetCut()
    {
        var exciterOff = LowCutChoices.SetCabinet(Original, LowCutGroup.Exciters, 0);

        Assert.True(LowCutChoices.IsRisky(exciterOff, LowCutGroup.Exciters, null));
        Assert.False(LowCutChoices.IsRisky(exciterOff, LowCutGroup.Exciters, 90)); // the table's own cut wins
        Assert.False(LowCutChoices.IsRisky(Original, LowCutGroup.Exciters, null)); // two 90 Hz cuts
        Assert.True(LowCutChoices.IsRisky(Original, LowCutGroup.Exciters, 40));
        Assert.False(LowCutChoices.IsRisky(exciterOff, LowCutGroup.Backbox, 0));
    }

    [Fact]
    public void CabinetCuts_SurviveSaveAndLoad()
    {
        var path = Path.Combine(Path.GetTempPath(), $"cabsound-{Guid.NewGuid():N}.json");
        try
        {
            var sound = LowCutChoices.SetCabinet(Original, LowCutGroup.Exciters, 60);
            CabSoundDataFile.Save(path, CabSoundData.Defaults() with { Sound = sound });

            Assert.Equal(sound, CabSoundDataFile.Load(path).Sound);
        }
        finally { File.Delete(path); }
    }

    [Theory]
    [InlineData(10, 3, "cabinet +10, table +3 = +13 dB")]
    [InlineData(-12, 0, "cabinet -12, table 0 = -12 dB")]
    [InlineData(10, -2, "cabinet +10, table -2 = +8 dB")]
    public void LevelSum_ShowsHowATableLevelAddsUp(int cabinet, int table, string expected) =>
        Assert.Equal(expected, LowCutChoices.LevelSum(cabinet, table));
}
