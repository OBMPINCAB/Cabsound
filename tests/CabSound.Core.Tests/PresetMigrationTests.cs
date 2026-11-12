using CabSound.Core;
using Xunit;

namespace CabSound.Core.Tests;

public class PresetMigrationTests
{
    private static CabSoundData Old(SoundSettings? sound = null) => CabSoundData.Defaults() with
    {
        Sound = sound, SsfBoostLimitDb = 3,
        Tables = [new TableLevel("VP.A", 90, 66, 1, 2, 3, 0, 120, null)],
    };

    private static (int?, int?) Cuts(Preset p) => (p.BackboxCut, p.ExciterCut);

    [Fact]
    public void Apply_FirstTime_PresetOneGetsTheCabinetCuts_TablesGoOnIt_BoostLimitSix()
    {
        var (d, first) = PresetMigration.Apply(Old(new SoundSettings(BackboxCut: 90, ExciterCut: 0)));

        Assert.True(first);
        Assert.Equal(new Preset("Default", 0, 0, 0, 90, 0), d.Presets![0]);
        Assert.Equal(new Preset("Preset 2", 0, 0, 0, 90, 0), d.Presets[1]);
        Assert.Equal(6, d.Presets.Count);
        Assert.Equal(6, d.SsfBoostLimitDb);
        Assert.Equal(new TableLevel("VP.A", 90, 66, 1, 2, 3, 0, 120, null, 0), d.Tables[0]);
    }

    [Fact]
    public void Apply_FirstTime_OriginalAndGentle()
    {
        Assert.Equal((null, null), Cuts(PresetMigration.Apply(Old()).Data.Presets![0])); // two 90 Hz cuts
        Assert.Equal((40, 60), Cuts(PresetMigration.Apply(Old(new SoundSettings(LowCutMode.Gentle))).Data.Presets![0]));
    }

    [Fact]
    public void Migrate_Twice_ChangesNothingMore()
    {
        var once = PresetMigration.Apply(Old()).Data;

        var (twice, first) = PresetMigration.Apply(once);

        Assert.False(first);
        Assert.Equal(once.Presets, twice.Presets);
        Assert.Equal(once.Tables, twice.Tables);
        Assert.Equal(6, twice.SsfBoostLimitDb);
    }

    [Fact]
    public void Apply_LaterStarts_LeaveTheBoostLimitAlone()
    {
        var d = PresetMigration.Apply(PresetMigration.Apply(Old()).Data with { SsfBoostLimitDb = 4 }).Data;

        Assert.Equal(4, d.SsfBoostLimitDb);
    }

    [Fact]
    public void Apply_DamagedData_IsRepaired()
    {
        var d = PresetMigration.Apply(Old() with
        {
            Presets = [new Preset("Only one")],
            Tables = [new TableLevel("VP.A", 90, 66, 0, 0, 0, Preset: 9)],
        }).Data;

        Assert.Equal(6, d.Presets!.Count);
        Assert.Equal(0, d.Tables[0].Preset);
    }
}
