using CabSound.Core;
using Xunit;

namespace CabSound.Core.Tests;

/// <summary>
/// Low cuts per group. On this cabinet the amp builds the sub from the backbox channels and the shaker
/// from the exciter channels, so these two cuts are the sub and shaker controls. They live in the presets;
/// the cabinet's old setting is only read once, to make the first preset.
/// </summary>
public class CabinetLowCutTests
{
    private static readonly SoundSettings Original = new();
    private static readonly SoundSettings Gentle = new(LowCutMode.Gentle);

    [Fact]
    public void Cabinet_OldSetting_OwnCutElseTheOldPreset()
    {
        Assert.Null(LowCutChoices.Cabinet(Original, LowCutGroup.Backbox)); // null = the two original 90 Hz cuts
        Assert.Null(LowCutChoices.Cabinet(Original, LowCutGroup.Exciters));
        Assert.Equal(40, LowCutChoices.Cabinet(Gentle, LowCutGroup.Backbox));
        Assert.Equal(60, LowCutChoices.Cabinet(Gentle, LowCutGroup.Exciters));
        Assert.Equal(0, LowCutChoices.Cabinet(new SoundSettings(ExciterCut: 0), LowCutGroup.Exciters));
        Assert.Equal(150, LowCutChoices.Cabinet(new SoundSettings(LowCutMode.Gentle, BackboxCut: 150), LowCutGroup.Backbox));
    }

    [Fact]
    public void LowCuts_NullIsTheTwoOriginalCuts_ZeroIsNone()
    {
        Assert.Equal([90, 90], EqApoFile.LowCuts(null));
        Assert.Empty(EqApoFile.LowCuts(0));
        Assert.Equal([150], EqApoFile.LowCuts(150));
    }

    [Fact]
    public void Build_WritesTheCutsPerGroup()
    {
        var text = EqApoFile.Build(new TableLevel("VP.X", 100, 66, 0, 0, 0, 0, 40, 120), new GroupLevels(0, 0, 0, 0), Original, false, 0);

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
    public void TableLabel_OwnCutIsTheCut_NoOwnCutSaysThePresets()
    {
        Assert.Equal("120 Hz", LowCutChoices.TableLabel(new Preset("P", ExciterCut: 60), LowCutGroup.Exciters, 120));
        Assert.Equal("Off", LowCutChoices.TableLabel(new Preset("P", ExciterCut: 60), LowCutGroup.Exciters, 0));
        Assert.Equal("Preset's cut (60 Hz)", LowCutChoices.TableLabel(new Preset("P", ExciterCut: 60), LowCutGroup.Exciters, null));
        Assert.Equal("Preset's cut (Off)", LowCutChoices.TableLabel(new Preset("P", BackboxCut: 0), LowCutGroup.Backbox, null));
        Assert.Equal("Preset's cut (2× 90 Hz)", LowCutChoices.TableLabel(new Preset("P"), LowCutGroup.Backbox, null));
    }

    [Fact]
    public void IsRisky_ATableWithoutItsOwnCut_FollowsThePresetsCut()
    {
        var exciterOff = new Preset("P", ExciterCut: 0);

        Assert.True(LowCutChoices.IsRisky(exciterOff, LowCutGroup.Exciters, null, null));
        Assert.False(LowCutChoices.IsRisky(exciterOff, LowCutGroup.Exciters, 90, null)); // the table's own cut wins
        Assert.False(LowCutChoices.IsRisky(new Preset("P"), LowCutGroup.Exciters, null, null)); // two 90 Hz cuts
        Assert.True(LowCutChoices.IsRisky(new Preset("P"), LowCutGroup.Exciters, 40, null));
        Assert.True(LowCutChoices.IsRisky(new Preset("P", ExciterCut: 50), LowCutGroup.Exciters, null, null));
        Assert.False(LowCutChoices.IsRisky(new Preset("P", BackboxCut: 0), LowCutGroup.Backbox, null, null));
    }

    [Fact]
    public void OldCabinetCuts_SurviveSaveAndLoad()
    {
        var path = Path.Combine(Path.GetTempPath(), $"cabsound-{Guid.NewGuid():N}.json");
        try
        {
            var sound = new SoundSettings(ExciterCut: 60);
            CabSoundDataFile.Save(path, CabSoundData.Defaults() with { Sound = sound });

            Assert.Equal(sound, CabSoundDataFile.Load(path).Sound);
        }
        finally { File.Delete(path); }
    }

    [Theory]
    [InlineData(2, 1, "preset +2, table +1 = +3 dB")]
    [InlineData(5, 4, "preset +5, table +4 = +6 dB (limit)")]
    [InlineData(-6, -8, "preset -6, table -8 = -10 dB (limit)")]
    [InlineData(3, 3, "preset +3, table +3 = +6 dB (limit)")]
    [InlineData(-4, 0, "preset -4, table 0 = -4 dB")]
    [InlineData(0, -2, "preset 0, table -2 = -2 dB")]
    public void LevelSum_ShowsHowATableLevelAddsUp(int preset, int table, string expected) =>
        Assert.Equal(expected, LowCutChoices.LevelSum(preset, table, 10, 6));
}
