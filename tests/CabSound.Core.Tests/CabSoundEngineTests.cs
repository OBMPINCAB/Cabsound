using CabSound.Core;
using Xunit;

namespace CabSound.Core.Tests;

public class CabSoundEngineTests
{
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

    private static CabSoundData Data(params TableLevel[] extra) => new(
        new GroupLevels(-10, 10, 10, 0), false, 10,
        [new TableLevel("System", 100, 66, 0, 0, 0), new TableLevel("VP.A", 43, 66, 2, 0, -1), .. extra]);

    private static (CabSoundEngine Engine, FakeOutput Out) OnTableA(CabSoundData? data = null)
    {
        var output = new FakeOutput();
        var engine = new CabSoundEngine(data ?? Data(), output);
        engine.TableChanged("VP.A", 0);
        output.Volumes.Clear();
        output.Includes.Clear();
        return (engine, output);
    }

    [Fact]
    public void TableChanged_SetsVolumeAndWritesIncludeAtOnce()
    {
        var output = new FakeOutput();
        var engine = new CabSoundEngine(Data(), output);

        engine.TableChanged("VP.A", 0);

        Assert.Equal([43], output.Volumes);
        // totals backbox -8 / rear 10 / front 9 -> headroom 10
        Assert.Contains("Channel: L R\r\nPreamp: -18 DB", Assert.Single(output.Includes));
        Assert.Equal("VP.A", engine.CurrentTable);
    }

    [Fact]
    public void TableUp_SetsVolumeAtOnce_AndShowsPopup()
    {
        var (engine, output) = OnTableA();

        engine.Handle(CabAction.TableUp, 10);

        Assert.Equal([44], output.Volumes);
        Assert.Equal(new PopupInfo("VP.A", "Table volume", "44", false, 0.44), Assert.Single(output.Popups));
    }

    [Fact]
    public void BackglassUp_WritesIncludeOnlyAfterDelay()
    {
        var (engine, output) = OnTableA();

        engine.Handle(CabAction.BackglassUp, 0);
        engine.Tick(299);
        Assert.Empty(output.Includes);

        engine.Tick(300);
        Assert.Single(output.Includes);
        Assert.Equal(new PopupInfo("VP.A", "Backbox", "+3 dB", false, 0.65), Assert.Single(output.Popups));
    }

    [Fact]
    public void FrontButtons_AdjustTheLockbarPair_RlRr()
    {
        // Measured on the cabinet: RL RR play from the exciters near the player (VPX 6-channel mode)
        var (engine, output) = OnTableA();

        engine.Handle(CabAction.FrontDown, 0);

        Assert.Equal(new PopupInfo("VP.A", "Front exciters", "-1 dB", false, 0.45), Assert.Single(output.Popups));
        var t = engine.Current;
        Assert.Equal(-1, t.RearDb);   // RL RR
        Assert.Equal(-1, t.FrontDb);  // SL SR untouched
    }

    [Fact]
    public void Changes_SaveDataAfterTwoSeconds()
    {
        var (engine, output) = OnTableA();

        engine.Handle(CabAction.FrontDown, 0);
        engine.Tick(1999);
        Assert.Empty(output.Saves);

        engine.Tick(2000);
        var saved = Assert.Single(output.Saves);
        Assert.Equal(-1, saved.Tables.Single(t => t.Name == "VP.A").RearDb);
        Assert.Equal(new GroupLevels(-10, 10, 10, 0), saved.Calibration);
    }

    [Fact]
    public void AtLimit_FlagsPopup()
    {
        var (engine, output) = OnTableA(Data(new TableLevel("VP.Loud", 50, 66, 10, 0, 0)));
        engine.TableChanged("VP.Loud", 0);

        engine.Handle(CabAction.BackglassUp, 0);

        Assert.Equal(new PopupInfo("VP.Loud", "Backbox", "+10 dB", true, 1.0), Assert.Single(output.Popups));
    }

    [Fact]
    public void NewTable_IsSavedAfterFirstChange()
    {
        var output = new FakeOutput();
        var engine = new CabSoundEngine(Data(), output);

        engine.TableChanged("VP.New", 0);
        engine.Handle(CabAction.TableDown, 0);
        engine.Flush();

        Assert.Equal([100, 99], output.Volumes);
        Assert.Equal(new TableLevel("VP.New", 99, 66, 0, 0, 0), output.Saves.Single().Tables.Single(t => t.Name == "VP.New"));
    }

    [Fact]
    public void Flush_WritesPendingIncludeAndData()
    {
        var (engine, output) = OnTableA();
        engine.Handle(CabAction.BackglassUp, 0);

        engine.Flush();
        engine.Tick(10_000);

        Assert.Single(output.Includes);
        Assert.Single(output.Saves);
    }

    [Fact]
    public void Flush_SavesEvenWhenNothingIsPending_SoAnEarlierFailedWriteIsRepaired()
    {
        // A save that failed earlier was already taken off the schedule; exit must still save
        var (engine, output) = OnTableA();
        engine.Handle(CabAction.TableUp, 0);
        engine.Tick(5000);
        output.Includes.Clear();
        output.Saves.Clear();

        engine.Flush();

        Assert.Single(output.Includes);
        Assert.Equal(44, Assert.Single(output.Saves).Tables.Single(t => t.Name == "VP.A").Volume);
    }

    [Fact]
    public void UnhandledActions_DoNothing()
    {
        var (engine, output) = OnTableA();

        engine.Handle(CabAction.OpenMenu, 0);
        engine.Handle(CabAction.NightMode, 0);
        engine.Tick(10_000);

        Assert.Equal(0, output.Calls);
    }

    [Fact]
    public void VolumeStep_FromData_SetsStepSize()
    {
        var (engine, output) = OnTableA(Data() with { VolumeStep = 5 });

        engine.Handle(CabAction.TableUp, 0);

        Assert.Equal([48], output.Volumes);
    }

    [Fact]
    public void SetVolumeStep_ChangesStepAndIsSaved()
    {
        var (engine, output) = OnTableA();

        engine.SetVolumeStep(2, 0);
        engine.Handle(CabAction.TableDown, 0);
        engine.Flush();

        Assert.Equal([41], output.Volumes);
        Assert.Equal(2, output.Saves.Last().VolumeStep);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(50, 10)]
    public void SetVolumeStep_StaysBetween1And10(int asked, int expected)
    {
        var (engine, _) = OnTableA();

        engine.SetVolumeStep(asked, 0);

        Assert.Equal(expected, engine.Snapshot().VolumeStep);
    }

    [Fact]
    public void Popup_HasLevelBarFraction()
    {
        var (engine, output) = OnTableA();

        engine.Handle(CabAction.TableUp, 0);      // 44 of 100
        engine.Handle(CabAction.BackglassUp, 0);  // +3 dB of -10..+10

        Assert.Equal(0.44, output.Popups[0].Level, 3);
        Assert.Equal(0.65, output.Popups[1].Level, 3);
    }

    [Fact]
    public void Popup_LevelBar_StaysFullBeyondTheLimit()
    {
        var (engine, output) = OnTableA(Data(new TableLevel("VP.Totan", 50, 66, 20, 0, 0)));
        engine.TableChanged("VP.Totan", 0);

        engine.Handle(CabAction.BackglassDown, 0); // 19 dB, past the +10 limit

        Assert.Equal(1.0, output.Popups.Single().Level, 3);
    }

    [Fact]
    public void Current_IsTheRunningTablesLevels_EvenWhenNew()
    {
        var (engine, _) = OnTableA();
        Assert.Equal(new TableLevel("VP.A", 43, 66, 2, 0, -1), engine.Current);

        engine.TableChanged("VP.New", 0);
        Assert.Equal(new TableLevel("VP.New", 100, 66, 0, 0, 0), engine.Current);
    }

    [Fact]
    public void Snapshot_KeepsSettingsAndCurrentTables()
    {
        var data = Data() with { DeviceId = "dev", SwitchOverBackup = "bak" };
        var (engine, _) = OnTableA(data);
        engine.Handle(CabAction.TableUp, 0);

        var snap = engine.Snapshot();

        Assert.Equal("dev", snap.DeviceId);
        Assert.Equal("bak", snap.SwitchOverBackup);
        Assert.Equal(44, snap.Tables.Single(t => t.Name == "VP.A").Volume);
    }
}
