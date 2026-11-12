using CabSound.Core;
using Xunit;

namespace CabSound.Core.Tests;

/// <summary>Presets in the engine: a table's preset, bulk assign, and editing the presets themselves.</summary>
public class CabSoundEnginePresetTests
{
    private const string Dip = "Filter: ON PK Fc 250 Hz Gain -2 dB Q 1.0\r\n";
    private const string Filters = "Filter: ON HP Fc 90 Hz\r\nFilter: ON HP Fc 90 Hz\r\n" + Dip;

    private sealed class FakeOutput : IEngineOutput
    {
        public List<int> Volumes { get; } = [];
        public List<string> Includes { get; } = [];
        public List<CabSoundData> Saves { get; } = [];
        public List<PopupInfo> Popups { get; } = [];
        public int Calls => Volumes.Count + Includes.Count + Saves.Count + Popups.Count;

        public void SetVolume(int percent) => Volumes.Add(percent);
        public void WriteInclude(string text) => Includes.Add(text);
        public void SaveData(CabSoundData data) => Saves.Add(data);
        public void ShowPopup(PopupInfo info) => Popups.Add(info);
    }

    /// <summary>Calibration backbox -10, exciters +10; boost limit 6 so headroom is 16. Preset 2 = backbox +2, exciter cut off.</summary>
    private static CabSoundData Data()
    {
        var presets = Presets.Defaults(null, null);
        presets[1] = new Preset("Loud", BackboxDb: 2, ExciterCut: 0);
        return new CabSoundData(new GroupLevels(-10, 10, 10, 0), false, 10,
            [new TableLevel("System", 100, 66, 0, 0, 0), new TableLevel("VP.A", 43, 66, 2, 0, -1), new TableLevel("VP.B", 30, 66, 1, 1, 1, 0, 120, 60)])
        {
            SsfBoostLimitDb = 6, Presets = presets,
        };
    }

    private static (CabSoundEngine Engine, FakeOutput Out) OnTableA(CabSoundData? data = null)
    {
        var output = new FakeOutput();
        var engine = new CabSoundEngine(data ?? Data(), output);
        engine.TableChanged("VP.A", 0);
        output.Volumes.Clear();
        output.Includes.Clear();
        return (engine, output);
    }

    // --- A table's preset ---

    [Fact]
    public void SetPreset_RunningTable_RewritesTheFileWithThePresetsLevelsAndCuts()
    {
        var (engine, output) = OnTableA();

        engine.SetPreset("VP.A", 1, 0);
        engine.Tick(300);
        engine.Tick(2000);

        var text = output.Includes[^1];
        Assert.Contains("Channel: L R\r\n" + Filters + "Preamp: -22 dB", text);   // -10 + (2 + 2) - 16
        Assert.Contains("Channel: RL RR\r\n" + Dip + "Preamp: -7 dB", text);       // exciter cut off; 10 - 1 - 16
        Assert.Equal(1, Assert.Single(output.Saves).Tables.Single(t => t.Name == "VP.A").Preset);
        Assert.Equal(2, engine.Current.BackglassDb); // the table's own adjustment is untouched
    }

    [Fact]
    public void SetPreset_OtherTable_SavesButDoesNotRewriteTheFile()
    {
        var (engine, output) = OnTableA();

        engine.SetPreset("VP.B", 1, 0);
        engine.Tick(5000);

        Assert.Empty(output.Includes);
        Assert.Empty(output.Volumes);
        Assert.Equal(1, Assert.Single(output.Saves).Tables.Single(t => t.Name == "VP.B").Preset);
    }

    [Fact]
    public void SetPreset_Same_DoesNothing()
    {
        var (engine, output) = OnTableA();

        engine.SetPreset("VP.A", 0, 0);
        engine.Tick(5000);

        Assert.Equal(0, output.Calls);
    }

    [Fact]
    public void SetPreset_OutsideTheSix_IsTheFirst()
    {
        var (engine, _) = OnTableA();
        engine.SetPreset("VP.A", 1, 0);

        engine.SetPreset("VP.A", 9, 0);

        Assert.Equal(0, engine.Current.Preset);
    }

    [Fact]
    public void StepPreset_WrapsAroundTheSix()
    {
        var (engine, _) = OnTableA();

        engine.StepPreset(-1, 0);
        Assert.Equal(5, engine.Current.Preset);

        engine.StepPreset(+1, 0);
        Assert.Equal(0, engine.Current.Preset);
    }

    [Fact]
    public void PutOnPreset_WithClear_ZeroesOwnAdjustmentsAndCuts_KeepsVolume()
    {
        var (engine, output) = OnTableA();

        engine.PutOnPreset(["VP.A", "VP.B"], 1, clearOwn: true, 0);
        engine.Tick(2000);

        var saved = Assert.Single(output.Saves).Tables;
        Assert.Equal(new TableLevel("VP.A", 43, 66, 0, 0, 0, Preset: 1), saved.Single(t => t.Name == "VP.A"));
        Assert.Equal(new TableLevel("VP.B", 30, 66, 0, 0, 0, Preset: 1), saved.Single(t => t.Name == "VP.B"));
    }

    [Fact]
    public void PutOnPreset_WithoutClear_KeepsOwnAdjustments()
    {
        var (engine, _) = OnTableA();

        engine.PutOnPreset(["VP.B"], 2, clearOwn: false, 0);

        Assert.Equal(new TableLevel("VP.B", 30, 66, 1, 1, 1, 0, 120, 60, 2), engine.State.Tables.Single(t => t.Name == "VP.B"));
    }

    [Fact]
    public void PutOnPreset_Undo_RestoresEveryRow()
    {
        var (engine, _) = OnTableA();
        string[] names = ["VP.A", "VP.B", "VP.New"];
        engine.SaveUndoPoint(names);
        engine.PutOnPreset(names, 2, clearOwn: true, 0);
        Assert.Contains(engine.Snapshot().Tables, t => t.Name == "VP.New");

        engine.Undo(0);

        var tables = engine.Snapshot().Tables;
        Assert.Equal(new TableLevel("VP.A", 43, 66, 2, 0, -1), tables.Single(t => t.Name == "VP.A"));
        Assert.Equal(new TableLevel("VP.B", 30, 66, 1, 1, 1, 0, 120, 60), tables.Single(t => t.Name == "VP.B"));
        Assert.DoesNotContain(tables, t => t.Name == "VP.New");
    }

    [Fact]
    public void Reset_KeepsThePreset()
    {
        var (engine, _) = OnTableA();
        engine.SetPreset("VP.A", 3, 0);

        engine.Reset("VP.A", 0);

        Assert.Equal(new TableLevel("VP.A", 100, 66, 0, 0, 0, Preset: 3), engine.Current);
    }

    [Fact]
    public void CopyLevels_CopiesThePreset()
    {
        var (engine, _) = OnTableA();
        engine.SetPreset("VP.A", 4, 0);

        engine.CopyLevels("VP.A", ["VP.B"], 0);

        Assert.Equal(4, engine.State.Tables.Single(t => t.Name == "VP.B").Preset);
    }

    [Fact]
    public void State_HasThePresets_AndAppliedUsesTheSum()
    {
        var (engine, _) = OnTableA();
        engine.SetPreset("VP.A", 1, 0);

        var s = engine.State;

        Assert.Equal(6, s.Presets.Count);
        Assert.Equal("Loud", s.Presets[1].Name);
        Assert.Equal(-22, s.Applied.Backglass);
        Assert.Equal(16, s.HeadroomDb);
    }

    [Fact]
    public void OldDataWithoutPresets_StartsOnPresetsMadeFromTheCabinetCuts()
    {
        var data = Data() with { Presets = null, Sound = new SoundSettings(LowCutMode.Gentle) };

        var (engine, _) = OnTableA(data);

        Assert.Equal((40, 60), (engine.State.Presets[0].BackboxCut, engine.State.Presets[0].ExciterCut));
        Assert.Equal(6, engine.Snapshot().Presets!.Count);
    }

    [Fact]
    public void Popup_ShowsTheSum_AndTheLimit()
    {
        var data = Data();
        data.Presets![1] = new Preset("Loud", FrontDb: 5);
        var (engine, output) = OnTableA(data);
        engine.SetPreset("VP.A", 1, 0); // own Front -1, so the sum starts at +4

        engine.Handle(CabAction.FrontUp, 0);
        engine.Handle(CabAction.FrontUp, 0);

        Assert.Equal(("+5 dB", false), (output.Popups[0].Value, output.Popups[0].AtLimit));
        Assert.Equal(("+6 dB", true), (output.Popups[1].Value, output.Popups[1].AtLimit));
        Assert.Equal(1.0, output.Popups[1].Level);
    }
}
