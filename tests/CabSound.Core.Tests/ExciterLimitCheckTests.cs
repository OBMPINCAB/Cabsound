using CabSound.Core;
using Xunit;

namespace CabSound.Core.Tests;

public class ExciterLimitCheckTests
{
    /// <summary>Calibration backbox -3, rear -2, front 0; boost limit 6.</summary>
    private static ExciterLimitCheck Check() => new(new GroupLevels(Backglass: -3, Rear: -2, Front: 0, Sub: 0), 6);

    private static readonly GroupLevels Trial = new(Backglass: 3, Rear: 4, Front: 6, Sub: 0);

    private static ExciterLimitCheck OnFront()
    {
        var c = Check();
        c.Next();
        return c;
    }

    private static void Clean(ExciterLimitCheck c, int times)
    {
        for (var i = 0; i < times; i++) c.Clean();
    }

    /// <summary>Runs one group: Clean down to this cut, then Rattle there. rattleAt -1 = Clean all the way.</summary>
    private static void Run(ExciterLimitCheck c, int rattleAt)
    {
        if (rattleAt < 0) { Clean(c, 8); return; }
        Clean(c, rattleAt);
        c.Rattle();
    }

    /// <summary>A check on Result whose front and rear limits are these cuts (as indexes into the protective order).</summary>
    private static ExciterLimitCheck Done(int? frontLimit, int? rearLimit)
    {
        static int RattleAt(int? limit) => limit == 0 ? -1 : LowCutChoices.ProtectiveOrder.ToList().IndexOf(limit) + 1;
        var c = OnFront();
        Run(c, RattleAt(frontLimit));
        Run(c, RattleAt(rearLimit));
        Assert.Equal(LimitStep.Result, c.Step);
        return c;
    }

    [Fact]
    public void Prepare_PlaysLevelNoiseOnFrontExciters()
    {
        var c = Check();

        Assert.Equal(LimitStep.Prepare, c.Step);
        Assert.Equal(new CalibrationPlay([4, 5], false, Trial, null), c.Playing);
        Assert.Contains("Shaker volume", c.Instruction);
        Assert.Contains("loudest", c.Instruction);
    }

    [Fact]
    public void Trial_WithHandCalibrationAboveZero()
    {
        var c = new ExciterLimitCheck(new GroupLevels(Backglass: 10, Rear: 0, Front: 4, Sub: 3), 6);

        Assert.Equal(new GroupLevels(Backglass: 6, Rear: -4, Front: 0, Sub: 0), c.Playing!.Trial);
    }

    [Fact]
    public void Front_StartsAt150_StepsDownOnClean()
    {
        var c = OnFront();

        Assert.Equal(LimitStep.Front, c.Step);
        Assert.Equal(150, c.Cut);
        Assert.Equal(new CalibrationPlay([4, 5], true, Trial, 150), c.Playing);
        Assert.Contains("front exciters", c.Instruction);

        var walked = new List<int?>();
        for (var i = 0; i < 7; i++)
        {
            c.Clean();
            Assert.Equal(LimitStep.Front, c.Step);
            Assert.Equal(new CalibrationPlay([4, 5], true, Trial, c.Cut), c.Playing);
            walked.Add(c.Cut);
        }
        Assert.Equal([120, null, 90, 60, 50, 40, 0], walked);
    }

    [Fact]
    public void Rattle_InTheMiddle_LimitIsTheStepBefore()
    {
        var c = OnFront();
        Clean(c, 5);
        Assert.Equal(50, c.Cut);

        c.Rattle();

        Assert.Equal(60, c.FrontLimit);
        Assert.Equal(LimitStep.Rear, c.Step);
        Assert.Equal(150, c.Cut);
        Assert.Equal(new CalibrationPlay([6, 7], true, Trial, 150), c.Playing);
        Assert.Contains("rear exciters", c.Instruction);
        Assert.False(c.RattlesAtSafest);
    }

    [Fact]
    public void Rattle_At150_LimitIs150_AndFlagged()
    {
        var c = OnFront();

        c.Rattle();

        Assert.Equal(150, c.FrontLimit);
        Assert.True(c.RattlesAtSafest);
        Assert.Equal(LimitStep.Rear, c.Step);

        Clean(c, 8);
        Assert.Equal(LimitStep.Result, c.Step);
        Assert.Equal(150, c.CabinetLimit);
        Assert.Contains("even the safest cut rattles", c.ResultText);
    }

    [Fact]
    public void Rattle_At150_InTheRearGroup_IsFlaggedToo()
    {
        var c = OnFront();
        Clean(c, 8);

        c.Rattle();

        Assert.True(c.RattlesAtSafest);
        Assert.Equal(150, c.RearLimit);
    }

    [Fact]
    public void CleanAllTheWay_LimitIsOff()
    {
        var c = OnFront();

        Clean(c, 8);

        Assert.Equal(0, c.FrontLimit);
        Assert.Equal(LimitStep.Rear, c.Step);
        Assert.Equal(150, c.Cut);
    }

    [Fact]
    public void Rattle_AtTwoNineties_LimitIs120()
    {
        var c = OnFront();
        Clean(c, 2);
        Assert.Null(c.Cut);

        c.Rattle();

        Assert.Equal(120, c.FrontLimit);
        Assert.Equal(LimitStep.Rear, c.Step);
    }

    [Fact]
    public void Rattle_At90_LimitIsTwoNineties()
    {
        var c = OnFront();
        Clean(c, 3);
        Assert.Equal(90, c.Cut);

        c.Rattle();

        Assert.Null(c.FrontLimit);
        Assert.Equal(LimitStep.Rear, c.Step);   // done with "two 90 Hz cuts", not "not done"
    }

    [Theory]
    [InlineData(60, 90, 90)]
    [InlineData(90, 60, 90)]
    [InlineData(null, 90, null)]
    [InlineData(0, 0, 0)]
    [InlineData(0, 40, 40)]
    [InlineData(150, 0, 150)]
    public void CabinetLimit_IsTheMoreProtective(int? front, int? rear, int? cabinet)
    {
        var c = Done(front, rear);

        Assert.Equal(front, c.FrontLimit);
        Assert.Equal(rear, c.RearLimit);
        Assert.Equal(cabinet, c.CabinetLimit);
    }

    [Fact]
    public void Result_NothingPlays_TextNamesAllThree()
    {
        var c = Done(60, 90);

        Assert.Null(c.Playing);
        Assert.Equal("Lowest clean exciter cut: 90 Hz (front 60 Hz, rear 90 Hz)", c.ResultText);
        Assert.Contains("Shaker volume", c.Instruction);
        Assert.False(c.RattlesAtSafest);
    }

    [Fact]
    public void Result_UsesTheCabinetLabels()
    {
        Assert.Equal("Lowest clean exciter cut: Two 90 Hz cuts (original) (front Two 90 Hz cuts (original), rear Off)", Done(null, 0).ResultText);
    }

    [Fact]
    public void CleanAndRattle_OutsideFrontAndRear_DoNothing()
    {
        var c = Check();
        c.Clean();
        c.Rattle();
        Assert.Equal(LimitStep.Prepare, c.Step);

        var done = Done(60, 90);
        done.Clean();
        done.Rattle();
        done.Next();
        Assert.Equal(LimitStep.Result, done.Step);
        Assert.Equal(90, done.CabinetLimit);
    }

    [Fact]
    public void Next_OnlyLeavesPrepare()
    {
        var c = OnFront();
        Clean(c, 2);

        c.Next();

        Assert.Equal(LimitStep.Front, c.Step);
        Assert.Null(c.Cut);
    }
}
