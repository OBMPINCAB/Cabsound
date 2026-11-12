using CabSound.Core;
using Xunit;
using static CabSound.Core.Speaker;

namespace CabSound.Core.Tests;

public class SpeakerCheckTests
{
    static readonly GroupLevels Calibration = new(Backglass: -12, Rear: 10, Front: 10, Sub: 0);
    static readonly Speaker[] Order = [RearRight, BackboxLeft, FrontLeft, RearLeft, BackboxRight, FrontRight];

    static SpeakerCheck Check() => new(Calibration, Order);

    /// <summary>A check on the Listen step.</summary>
    static SpeakerCheck Listening()
    {
        var check = Check();
        check.Next();
        return check;
    }

    static void AnswerAllCorrect(SpeakerCheck check)
    {
        while (check.Step == SpeakerStep.Listen) check.Heard(check.Current);
    }

    [Fact]
    public void StartsAtPrepare_PlayingBothBackboxSpeakers()
    {
        var check = Check();

        Assert.Equal(SpeakerStep.Prepare, check.Step);
        Assert.Equal([0, 1], check.PlayingOn);
        Assert.Null(check.Verdict);
    }

    [Fact]
    public void Trial_IsTheCalibrationWithItsHighestGroupAtZero()
    {
        Assert.Equal(new GroupLevels(Backglass: -22, Rear: 0, Front: 0, Sub: 0), Check().Trial);
    }

    [Fact]
    public void Next_StartsWithTheFirstSpeakerOfTheOrder()
    {
        var check = Listening();

        Assert.Equal(SpeakerStep.Listen, check.Step);
        Assert.Equal(1, check.Number);
        Assert.Equal(RearRight, check.Current);
        Assert.Equal([7], check.PlayingOn);
    }

    [Fact]
    public void Heard_MovesToTheNextSpeaker()
    {
        var check = Listening();

        check.Heard(RearRight);

        Assert.Equal(2, check.Number);
        Assert.Equal(BackboxLeft, check.Current);
        Assert.Equal([0], check.PlayingOn);
    }

    [Fact]
    public void AfterTheSixth_ResultWithTheVerdict()
    {
        var check = Listening();

        AnswerAllCorrect(check);

        Assert.Equal(SpeakerStep.Result, check.Step);
        Assert.Null(check.PlayingOn);
        Assert.Equal(VerdictKind.AllCorrect, check.Verdict!.Kind);
    }

    [Fact]
    public void Verdict_UsesTheAnswers()
    {
        var check = Listening();

        check.Heard(null);   // Rear right: not heard
        AnswerAllCorrect(check);

        Assert.Equal("not heard: Rear right", check.Verdict!.Summary);
    }

    [Fact]
    public void Back_ReturnsToThePreviousSpeaker_AndItsNewAnswerCounts()
    {
        var check = Listening();
        check.Heard(null);
        check.Heard(BackboxLeft);

        check.Back();   // from speaker 3 to speaker 2
        check.Back();   // to speaker 1
        Assert.Equal(1, check.Number);
        Assert.Equal(RearRight, check.Current);
        AnswerAllCorrect(check);

        Assert.Equal(VerdictKind.AllCorrect, check.Verdict!.Kind);
    }

    [Fact]
    public void Back_AtTheFirstSpeaker_ReturnsToPrepare()
    {
        var check = Listening();

        check.Back();

        Assert.Equal(SpeakerStep.Prepare, check.Step);
        Assert.Equal([0, 1], check.PlayingOn);
    }

    [Fact]
    public void Heard_OutsideListen_DoesNothing()
    {
        var check = Check();
        check.Heard(FrontLeft);
        Assert.Equal(SpeakerStep.Prepare, check.Step);

        check.Next();
        AnswerAllCorrect(check);
        check.Heard(null);
        Assert.Equal(VerdictKind.AllCorrect, check.Verdict!.Kind);
    }

    [Fact]
    public void Next_OutsidePrepare_DoesNothing()
    {
        var check = Listening();
        check.Heard(RearRight);

        check.Next();

        Assert.Equal(2, check.Number);
    }

    [Fact]
    public void Again_StartsANewRunWithTheNewOrder_OldAnswersGone()
    {
        var check = Listening();
        check.Heard(null);
        AnswerAllCorrect(check);

        check.Again(Speakers.All);

        Assert.Equal(SpeakerStep.Listen, check.Step);
        Assert.Equal(1, check.Number);
        Assert.Equal(BackboxLeft, check.Current);
        Assert.Null(check.Verdict);
        AnswerAllCorrect(check);
        Assert.Equal(VerdictKind.AllCorrect, check.Verdict!.Kind);
    }

    [Fact]
    public void Again_BeforeTheResult_DoesNothing()
    {
        var check = Listening();
        check.Heard(RearRight);

        check.Again(Speakers.All);

        Assert.Equal(2, check.Number);
        Assert.Equal(BackboxLeft, check.Current);
    }

    [Fact]
    public void Order_MustHoldEachSpeakerOnce()
    {
        Assert.Throws<ArgumentException>(() => new SpeakerCheck(Calibration, Order[..5]));
        Assert.Throws<ArgumentException>(() => new SpeakerCheck(Calibration, [.. Order[..5], RearRight]));

        var check = Listening();
        AnswerAllCorrect(check);
        Assert.Throws<ArgumentException>(() => check.Again(Order[..5]));
    }
}
