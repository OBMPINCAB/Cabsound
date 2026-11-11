using CabSound.Core;
using Xunit;

namespace CabSound.Core.Tests;

/// <summary>Engine methods the CabSound window uses (step E).</summary>
public class CabSoundEngineWindowTests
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
    public void SetLevels_RunningTable_AppliesVolumeAndWritesIncludeAfter300ms()
    {
        var (engine, output) = OnTableA();

        engine.SetLevels(engine.Current with { Volume = 50, FrontDb = 1 }, 0);

        Assert.Equal([50], output.Volumes);
        engine.Tick(299);
        Assert.Empty(output.Includes);
        engine.Tick(300);
        Assert.Contains("Channel: SL SR\r\nPreamp: -2 DB", Assert.Single(output.Includes));
        Assert.Empty(output.Popups);
    }

    [Fact]
    public void SetLevels_OtherTable_DoesNotTouchRunningSound()
    {
        var (engine, output) = OnTableA();

        engine.SetLevels(new TableLevel("VP.B", 30, 66, 1, 1, 1), 0);
        engine.Tick(5000);

        Assert.Empty(output.Volumes);
        Assert.All(output.Includes, i => Assert.Contains("Channel: L R\r\nPreamp: -21 DB", i));
        Assert.Contains(new TableLevel("VP.B", 30, 66, 1, 1, 1), Assert.Single(output.Saves).Tables);
    }

    [Fact]
    public void SetLevels_Unchanged_WritesNothing()
    {
        var (engine, output) = OnTableA();

        engine.SetLevels(engine.Current, 0);
        engine.Tick(5000);

        Assert.Equal(0, output.Calls);
    }

    [Fact]
    public void Reset_GivesSystemVolumeAndZeroOffsets()
    {
        var (engine, output) = OnTableA();

        engine.Reset("VP.A", 0);

        Assert.Equal(new TableLevel("VP.A", 100, 66, 0, 0, 0), engine.Current);
        Assert.Equal([100], output.Volumes);
    }

    [Fact]
    public void CopyLevels_ToRunningTable_AppliesNow()
    {
        var (engine, output) = OnTableA(Data(new TableLevel("VP.B", 30, 50, -3, 1, 0)));

        engine.CopyLevels("VP.B", ["VP.A", "VP.C", "VP.B"], 0);

        Assert.Equal(new TableLevel("VP.A", 30, 66, -3, 1, 0), engine.Current);
        Assert.Equal([30], output.Volumes);
        var tables = engine.Snapshot().Tables;
        Assert.Contains(new TableLevel("VP.C", 30, 66, -3, 1, 0), tables);
        Assert.Contains(new TableLevel("VP.B", 30, 50, -3, 1, 0), tables);
    }
}
