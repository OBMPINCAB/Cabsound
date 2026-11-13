using CabSound.Core;
using Xunit;

namespace CabSound.Core.Tests;

/// <summary>Calibration in the engine: the wizard's date and values, and calibration mode.</summary>
public class CabSoundEngineCalibrationTests
{
    private const string Table = "VP.Some Table";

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

    /// <summary>Calibration backbox -12, exciters 0; boost limit 6. System volume 80, the table's 40; global 50.</summary>
    private static CabSoundData Data() =>
        new(new GroupLevels(-12, 0, 0, 0), false, 10,
            [new TableLevel("System", 80, 66, 0, 0, 0), new TableLevel(Table, 40, 66, 2, 0, -1)])
        {
            SsfBoostLimitDb = 6, GlobalVolume = 50, Presets = Presets.Defaults(null, null),
        };

    private static (CabSoundEngine Engine, FakeOutput Out) Engine(CabSoundData? data = null)
    {
        var output = new FakeOutput();
        return (new CabSoundEngine(data ?? Data(), output), output);
    }

    // --- What the Calibration tab shows ---

    [Fact]
    public void State_NeverCalibrated_ShowsNoDate_NotChangedByHand()
    {
        var (engine, _) = Engine();

        engine.SetCalibrationGroup(SsfGroup.Front, -1, 0);

        Assert.Null(engine.State.CalibratedOn);
        Assert.False(engine.State.CalibrationChangedByHand);
        Assert.Null(engine.State.ExciterLimit);
        Assert.False(engine.State.Calibrating);
    }

    [Fact]
    public void State_ShowsCalibrationInfo()
    {
        var data = Data() with
        {
            CalibratedOn = "2026-11-12", CalibratedValues = new GroupLevels(-12, 0, 0, 0), ExciterLimit = new ExciterLimit(60, "2026-11-12"),
        };
        var (engine, _) = Engine(data);

        Assert.Equal("2026-11-12", engine.State.CalibratedOn);
        Assert.False(engine.State.CalibrationChangedByHand);
        Assert.Equal(new ExciterLimit(60, "2026-11-12"), engine.State.ExciterLimit);

        engine.SetCalibrationGroup(SsfGroup.Front, -1, 0);

        Assert.Equal("2026-11-12", engine.State.CalibratedOn);
        Assert.True(engine.State.CalibrationChangedByHand);
    }

    [Fact]
    public void State_TellsWhetherATableRuns_AndTheSoundCardsName()
    {
        var (engine, _) = Engine(Data() with { DeviceId = "id-1", DeviceName = "USB Multi-Channel Audio Device" });

        Assert.False(engine.State.TableRunning);
        Assert.Equal("USB Multi-Channel Audio Device", engine.State.SoundCardName);

        engine.TableChanged("PinUP Popper", 0);
        Assert.False(engine.State.TableRunning);

        engine.TableChanged(Table, 0);
        Assert.True(engine.State.TableRunning);

        engine.SetSoundCard("id-2", "Other Card", 0);
        Assert.Equal("Other Card", engine.State.SoundCardName);
    }

    // --- Calibration mode ---

    private static readonly SoundSettings Sound = new();
    private static readonly DateOnly Today = new(2026, 11, 12);
    private static readonly GroupLevels Flat = new(-6, -6, -6, 0); // trial 0 / 0 / 0 minus the boost limit

    /// <summary>What the engine writes for this table outside calibration mode.</summary>
    private static (string Include, int Volume) Normal(string key, CabSoundData? data = null)
    {
        var (engine, output) = Engine(data);
        engine.TableChanged(key, 0);
        return (output.Includes[^1], output.Volumes[^1]);
    }

    private static (CabSoundEngine Engine, FakeOutput Out) Calibrating(CabSoundData? data = null)
    {
        var (engine, output) = Engine(data);
        Assert.True(engine.BeginCalibration());
        return (engine, output);
    }

    [Fact]
    public void Begin_RefusedWhileATableRuns()
    {
        var (engine, output) = Engine();
        engine.TableChanged(Table, 0);
        var calls = output.Calls;

        Assert.True(engine.TableRunning);
        Assert.False(engine.BeginCalibration());
        Assert.False(engine.Calibrating);
        Assert.Equal(calls, output.Calls);
    }

    [Theory]
    [InlineData("System")]
    [InlineData("PinUP Popper")]
    public void Begin_AllowedWithoutATable(string key)
    {
        var (engine, _) = Engine();
        engine.TableChanged(key, 0);

        Assert.False(engine.TableRunning);
        Assert.True(engine.BeginCalibration());
        Assert.True(engine.Calibrating);
    }

    [Fact]
    public void Begin_WritesFlatFileAndVolume10()
    {
        var (_, output) = Calibrating();

        Assert.Equal(EqApoFile.BuildCalibration(Flat, null, Sound), output.Includes[^1]);
        Assert.Equal(10, output.Volumes[^1]);
    }

    [Fact]
    public void Trial_IsWrittenAtOnce()
    {
        var (engine, output) = Calibrating();

        engine.SetCalibrationTrial(new GroupLevels(Backglass: -3, Rear: -5, Front: 0, Sub: 0), 60);

        Assert.Equal(EqApoFile.BuildCalibration(new GroupLevels(Backglass: -9, Rear: -11, Front: -6, Sub: 0), 60, Sound), output.Includes[^1]);
        Assert.Contains("Channel: RL RR\r\nFilter: ON HP Fc 60 Hz\r\n", output.Includes[^1]);
        Assert.Contains("Channel: SL SR\r\nFilter: ON HP Fc 60 Hz\r\n", output.Includes[^1]);
    }

    [Fact]
    public void Trial_KeepsTheCabinetsDipAndJackSwap()
    {
        var sound = new SoundSettings(Dip250: false, JacksSwapped: true);
        var (_, output) = Calibrating(Data() with { Sound = sound });

        Assert.Equal(EqApoFile.BuildCalibration(Flat, null, sound), output.Includes[^1]);
    }

    [Fact]
    public void Trial_WithoutBegin_DoesNothing()
    {
        var (engine, output) = Engine();

        engine.SetCalibrationTrial(new GroupLevels(-3, -5, 0, 0), 60);
        engine.SetCalibrationVolume(50);

        Assert.Equal(0, output.Calls);
    }

    [Fact]
    public void LimitCheckTrial_NeverAboveZero()
    {
        // Calibration set by hand above 0; the limit check's trial = calibration - highest + boost limit
        var (engine, output) = Calibrating(Data() with { Calibration = new GroupLevels(Backglass: 10, Rear: 0, Front: 4, Sub: 0) });

        engine.SetCalibrationTrial(new GroupLevels(Backglass: 6, Rear: -4, Front: 0, Sub: 0), null);

        Assert.Equal(EqApoFile.BuildCalibration(new GroupLevels(Backglass: 0, Rear: -10, Front: -6, Sub: 0), null, Sound), output.Includes[^1]);

        engine.SetCalibrationTrial(new GroupLevels(16, 6, 10, 0), null);

        Assert.DoesNotContain(output.Includes[^1].Split("\r\n"), l => l.StartsWith("Preamp: ") && l != "Preamp: 0 dB");
    }

    [Fact]
    public void Volume_GoesToWindowsAtOnce_Clamped()
    {
        var (engine, output) = Calibrating();

        engine.SetCalibrationVolume(35);
        engine.SetCalibrationVolume(140);
        engine.SetCalibrationVolume(-5);

        Assert.Equal([35, 100, 0], output.Volumes.TakeLast(3));
    }

    [Fact]
    public void KeysAndMenuDoNothingWhileCalibrating()
    {
        var (engine, output) = Calibrating();
        var (calls, before) = (output.Calls, engine.Snapshot());

        engine.Handle(CabAction.TableUp, 0);
        engine.Handle(CabAction.FrontUp, 0);
        engine.Handle(CabAction.GlobalDown, 0);
        engine.Handle(CabAction.NightMode, 0);
        engine.ApplyMenu(new MenuEffect(MenuRow.Backbox, +1, OverlayKind.Popup), [], 0);
        engine.ApplyMenu(new MenuEffect(MenuRow.NightMode, +1, OverlayKind.Popup), [], 0);
        engine.Tick(10_000);

        Assert.Equal(calls, output.Calls);
        Assert.False(engine.NightMode);
        Assert.Equal(before.Tables, engine.Snapshot().Tables);
        Assert.Equal(before.GlobalVolume, engine.Snapshot().GlobalVolume);
    }

    [Fact]
    public void WindowEditsWhileCalibrating_LeaveTheVolumeAndTheTrialFileAlone()
    {
        var (engine, output) = Calibrating();
        engine.SetCalibrationVolume(35);

        engine.SetGlobal(90, 0);
        engine.SetTableValue("System", LevelField.Volume, 55, 0);
        engine.SetNightMode(true);
        engine.SetCalibrationGroup(SsfGroup.Front, -4, 0);
        engine.Tick(10_000);

        Assert.Equal(35, output.Volumes[^1]);
        Assert.Equal(EqApoFile.BuildCalibration(Flat, null, Sound), output.Includes[^1]);
    }

    [Fact]
    public void Cancel_RestoresFileAndVolume()
    {
        var (engine, output) = Calibrating();
        engine.SetCalibrationTrial(new GroupLevels(-3, -5, 0, 0), 60);
        engine.SetCalibrationVolume(70);

        engine.EndCalibration(null, Today, 0);
        engine.Tick(10_000);

        Assert.False(engine.Calibrating);
        Assert.Equal(Normal("System").Include, output.Includes[^1]);
        Assert.Equal(40, output.Volumes[^1]); // System 80 x global 50 %
        Assert.Equal(new GroupLevels(-12, 0, 0, 0), engine.State.Calibration);
        Assert.Null(engine.State.CalibratedOn);
        Assert.False(engine.State.CanUndo);
        Assert.Empty(output.Saves);
    }

    [Fact]
    public void Apply_SavesValuesDateAndUndoPoint()
    {
        var (engine, output) = Calibrating(Data() with { Calibration = new GroupLevels(-12, 0, 0, 7) });

        engine.EndCalibration(new GroupLevels(Backglass: -3, Rear: -2, Front: 0, Sub: 99), Today, 0);

        var expected = new GroupLevels(Backglass: -3, Rear: -2, Front: 0, Sub: 7);
        Assert.False(engine.Calibrating);
        Assert.Equal(expected, engine.State.Calibration);
        Assert.Equal("2026-11-12", engine.State.CalibratedOn);
        Assert.False(engine.State.CalibrationChangedByHand);
        Assert.True(engine.State.CanUndo);
        Assert.Equal(40, output.Volumes[^1]);
        Assert.Equal(Normal("System", Data() with { Calibration = expected }).Include, output.Includes[^1]);

        Assert.Empty(output.Saves);
        engine.Tick(2000);
        Assert.Equal(expected, output.Saves[^1].Calibration);
        Assert.Equal("2026-11-12", output.Saves[^1].CalibratedOn);
        Assert.Equal(expected, output.Saves[^1].CalibratedValues);
    }

    [Fact]
    public void Apply_ClampsLikeTheSliders()
    {
        var (engine, _) = Calibrating();

        engine.EndCalibration(new GroupLevels(Backglass: -40, Rear: 12, Front: 0, Sub: 0), Today, 0);

        Assert.Equal(new GroupLevels(Backglass: -30, Rear: 10, Front: 0, Sub: 0), engine.State.Calibration);
        Assert.False(engine.State.CalibrationChangedByHand);
    }

    [Fact]
    public void Apply_ThenUndo_BringsTheOldCalibrationAndDateBack()
    {
        var before = Data() with { CalibratedOn = "2026-10-01", CalibratedValues = new GroupLevels(-12, 0, 0, 0) };
        var (engine, output) = Calibrating(before);
        engine.EndCalibration(new GroupLevels(-3, -2, 0, 0), Today, 0);

        engine.Undo(0);
        engine.Tick(2000);

        Assert.Equal(new GroupLevels(-12, 0, 0, 0), engine.State.Calibration);
        Assert.Equal("2026-10-01", engine.State.CalibratedOn);
        Assert.False(engine.State.CalibrationChangedByHand);
        Assert.Equal(Normal("System").Include, output.Includes[^1]);
    }

    [Fact]
    public void TableStart_EndsCalibration()
    {
        var (engine, output) = Calibrating();
        engine.SetCalibrationVolume(70);

        engine.TableChanged(Table, 0);

        Assert.False(engine.Calibrating);
        Assert.Equal(Normal(Table).Include, output.Includes[^1]);
        Assert.Equal(20, output.Volumes[^1]); // the table's 40 x global 50 %
    }

    [Fact]
    public void PopperStart_KeepsCalibrating()
    {
        var (engine, output) = Calibrating();
        engine.SetCalibrationVolume(70);

        engine.TableChanged("PinUP Popper", 0);

        Assert.True(engine.Calibrating);
        Assert.Equal(70, output.Volumes[^1]);
        Assert.Equal(EqApoFile.BuildCalibration(Flat, null, Sound), output.Includes[^1]);
    }

    [Fact]
    public void Flush_WhileCalibrating_WritesTheNormalState()
    {
        var (engine, output) = Calibrating();
        engine.SetCalibrationTrial(new GroupLevels(-3, -5, 0, 0), 60);
        engine.SetCalibrationVolume(70);

        engine.Flush();

        Assert.False(engine.Calibrating);
        Assert.Equal(Normal("System").Include, output.Includes[^1]);
        Assert.Equal(40, output.Volumes[^1]);
        Assert.Equal(new GroupLevels(-12, 0, 0, 0), output.Saves[^1].Calibration);
        Assert.Null(output.Saves[^1].CalibratedOn);
    }

    [Fact]
    public void EndWithoutBegin_DoesNothing()
    {
        var (engine, output) = Engine();

        engine.EndCalibration(new GroupLevels(-3, -2, 0, 0), Today, 0);
        engine.Tick(10_000);

        Assert.Equal(0, output.Calls);
        Assert.Equal(new GroupLevels(-12, 0, 0, 0), engine.State.Calibration);
        Assert.False(engine.State.CanUndo);
    }

    [Fact]
    public void BeginTwice_SecondReturnsTrueAndKeepsTheTrial()
    {
        var (engine, output) = Calibrating();
        engine.SetCalibrationTrial(new GroupLevels(-3, -5, 0, 0), 60);
        engine.SetCalibrationVolume(70);
        var calls = output.Calls;

        Assert.True(engine.BeginCalibration());

        Assert.Equal(calls, output.Calls);
        engine.TableChanged("PinUP Popper", 0);
        Assert.Equal(EqApoFile.BuildCalibration(new GroupLevels(-9, -11, -6, 0), 60, Sound), output.Includes[^1]);
    }

    [Fact]
    public void BeginAgainAfterEnd_StartsFlatAgain()
    {
        var (engine, output) = Calibrating();
        engine.SetCalibrationTrial(new GroupLevels(-3, -5, 0, 0), 60);
        engine.EndCalibration(null, Today, 0);

        Assert.True(engine.BeginCalibration());

        Assert.Equal(EqApoFile.BuildCalibration(Flat, null, Sound), output.Includes[^1]);
        Assert.Equal(10, output.Volumes[^1]);
    }

    [Theory]
    [InlineData(60)]
    [InlineData(null)]
    public void SaveExciterLimit_StoresCutAndDate(int? cut)
    {
        var (engine, output) = Engine();

        engine.SaveExciterLimit(cut, Today, 0);

        Assert.Equal(new ExciterLimit(cut, "2026-11-12"), engine.State.ExciterLimit);
        Assert.Empty(output.Saves);
        engine.Tick(2000);
        Assert.Equal(new ExciterLimit(cut, "2026-11-12"), output.Saves[^1].ExciterLimit);
    }

    // --- Speaker check: the jack swap fix while the check is open, and its saved result ---

    [Fact]
    public void SetSound_WhileCalibrating_RewritesTheCheckFileWithTheJackSwap()
    {
        var (engine, output) = Calibrating();
        var swapped = Sound with { JacksSwapped = true };

        engine.SetSound(swapped, 0);
        engine.Tick(10_000);

        Assert.Equal(EqApoFile.BuildCalibration(Flat, null, swapped), output.Includes[^1]);
        Assert.Contains("Copy: SL=RL SR=RR RL=SL RR=SR", output.Includes[^1]);
    }

    [Fact]
    public void EndCalibration_AfterSetSound_NormalFileHasTheJackSwap()
    {
        var (engine, output) = Calibrating();
        engine.SetSound(Sound with { JacksSwapped = true }, 0);

        engine.EndCalibration(null, Today, 0);
        engine.Tick(10_000);

        Assert.Equal(Normal("System", Data() with { Sound = Sound with { JacksSwapped = true } }).Include, output.Includes[^1]);
        Assert.True(output.Saves[^1].Sound!.JacksSwapped);
    }

    [Fact]
    public void SaveSpeakerCheck_StoresSummaryAndDate()
    {
        var (engine, output) = Engine();
        Assert.Null(engine.State.SpeakerCheck);

        engine.SaveSpeakerCheck("all correct", Today, 0);

        Assert.Equal(new SpeakerCheckResult("all correct", "2026-11-12"), engine.State.SpeakerCheck);
        engine.Tick(2000);
        Assert.Equal(new SpeakerCheckResult("all correct", "2026-11-12"), output.Saves[^1].SpeakerCheck);
    }

    [Fact]
    public void SaveToolWindowPlace_IsInTheStateAndSaved()
    {
        var (engine, output) = Engine();
        Assert.Null(engine.State.ToolWindow);

        engine.SaveToolWindowPlace(new ToolWindowPlace(90, 2500, 300), 0);

        Assert.Equal(new ToolWindowPlace(90, 2500, 300), engine.State.ToolWindow);
        engine.Tick(2000);
        Assert.Equal(new ToolWindowPlace(90, 2500, 300), output.Saves[^1].ToolWindow);
    }

    [Fact]
    public void SaveToolWindowPlace_SamePlace_DoesNotSaveAgain()
    {
        var (engine, output) = Engine();
        engine.SaveToolWindowPlace(new ToolWindowPlace(90, 2500, 300), 0);
        engine.Tick(2000);
        var saves = output.Saves.Count;

        engine.SaveToolWindowPlace(new ToolWindowPlace(90, 2500, 300), 3000);
        engine.Tick(6000);

        Assert.Equal(saves, output.Saves.Count);
    }

    [Fact]
    public void State_Calibrating_IsTrueBetweenBeginAndEnd()
    {
        var (engine, _) = Engine();
        Assert.False(engine.State.Calibrating);

        engine.BeginCalibration();
        Assert.True(engine.State.Calibrating);

        engine.EndCalibration(null, Today, 0);
        Assert.False(engine.State.Calibrating);
    }
}
