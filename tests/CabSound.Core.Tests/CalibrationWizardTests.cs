using CabSound.Core;
using Xunit;

namespace CabSound.Core.Tests;

public class CalibrationWizardTests
{
    private static readonly GroupLevels Flat = new(0, 0, 0, 0);
    private static readonly int[] Front = [4, 5], Backbox = [0, 1], Rear = [6, 7];

    private static CalibrationWizard Wizard() => new(new GroupLevels(-12, 0, 0, 0));

    /// <summary>Types readings one after the other; every one must be accepted.</summary>
    private static void Type(CalibrationWizard w, params string[] readings)
    {
        foreach (var r in readings) Assert.True(w.Enter(r), $"'{r}' refused: {w.Hint}");
    }

    private static CalibrationWizard ToLoudness(string room = "40")
    {
        var w = Wizard();
        Type(w, room);
        w.Next();
        return w;
    }

    private static CalibrationWizard ToBackboxKnob(string reference = "75")
    {
        var w = ToLoudness();
        Type(w, reference);
        w.Next();
        return w;
    }

    /// <summary>Room 40, reference 75, backbox knob 75, rear knob 75.</summary>
    private static CalibrationWizard ToFineTrim()
    {
        var w = ToBackboxKnob();
        Type(w, "75");
        w.Next();
        Type(w, "75");
        w.Next();
        Assert.Equal(WizardStep.FineTrim, w.Step);
        return w;
    }

    /// <summary>Fine trim medians front 75 / backbox 78 / rear 77, so the new calibration is backbox -3, rear -2, front 0.</summary>
    private static CalibrationWizard ToCheck()
    {
        var w = ToFineTrim();
        Type(w, "75", "78", "77", "75", "78", "77", "75", "78", "77");
        w.Next();
        Assert.Equal(WizardStep.Check, w.Step);
        return w;
    }

    private static CalibrationWizard ToLeftRight()
    {
        var w = ToCheck();
        Type(w, "75", "75", "75");
        w.Next();
        Assert.Equal(WizardStep.LeftRight, w.Step);
        return w;
    }

    private static readonly GroupLevels New = new(Backglass: -3, Rear: -2, Front: 0, Sub: 0);

    // --- CalibrationPlay ---

    [Fact]
    public void Play_ComparesByValue()
    {
        Assert.Equal(new CalibrationPlay([4, 5], false, Flat, null), new CalibrationPlay([4, 5], false, Flat, null));
        Assert.Equal(new CalibrationPlay([4, 5], false, Flat, null).GetHashCode(), new CalibrationPlay([4, 5], false, Flat, null).GetHashCode());
        Assert.NotEqual(new CalibrationPlay([4, 5], false, Flat, null), new CalibrationPlay([4], false, Flat, null));
        Assert.NotEqual(new CalibrationPlay([4, 5], false, Flat, null), new CalibrationPlay([4, 5], true, Flat, null));
        Assert.NotEqual(new CalibrationPlay([4, 5], false, Flat, null), new CalibrationPlay([4, 5], false, Flat, 60));
        Assert.NotEqual(new CalibrationPlay([4, 5], false, Flat, null), new CalibrationPlay([4, 5], false, New, null));
    }

    // --- Step 1: Prepare ---

    [Fact]
    public void Prepare_AsksTheRoomReading_NothingPlays()
    {
        var w = Wizard();

        Assert.Equal(WizardStep.Prepare, w.Step);
        Assert.Null(w.Playing);
        Assert.False(w.CanNext);
        Assert.False(w.CanBack);
        Assert.NotEqual("", w.Prompt);
        Assert.Contains("A-weighting", w.Instruction);
        Assert.Contains("Slow", w.Instruction);

        Assert.True(w.Enter("40"));
        Assert.True(w.CanNext);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("")]
    [InlineData("29")]
    [InlineData("111")]
    public void Prepare_RefusesWhatIsNoReading(string text)
    {
        var w = Wizard();

        Assert.False(w.Enter(text));
        Assert.False(w.CanNext);
        Assert.False(string.IsNullOrEmpty(w.Hint));
    }

    [Fact]
    public void Next_WhenCannot_DoesNothing()
    {
        var w = Wizard();

        w.Next();

        Assert.Equal(WizardStep.Prepare, w.Step);
    }

    // --- Step 2: Loudness ---

    [Fact]
    public void Loudness_PlaysFrontExciters_Flat()
    {
        var w = ToLoudness();

        Assert.Equal(WizardStep.Loudness, w.Step);
        Assert.Equal(new CalibrationPlay([4, 5], false, Flat, null), w.Playing);
        Assert.False(w.CanNext);
        Assert.True(w.CanBack);
        Assert.Contains("75", w.Instruction);
    }

    [Theory]
    [InlineData("40", "64.9", "louder")]
    [InlineData("40", "85.1", "quieter")]
    [InlineData("60", "69", "above the room")]
    [InlineData("40", "abc", "reading")]
    public void Loudness_Refuses(string room, string text, string hint)
    {
        var w = ToLoudness(room);

        Assert.False(w.Enter(text));
        Assert.Contains(hint, w.Hint);
        Assert.False(w.CanNext);
    }

    [Theory]
    [InlineData("65")]
    [InlineData("85")]
    public void Loudness_Accepts65And85(string text)
    {
        var w = ToLoudness();

        Assert.True(w.Enter(text));
        Assert.True(w.CanNext);
    }

    [Fact]
    public void Loudness_RoomExactly10Below_IsAccepted()
    {
        var w = ToLoudness("60");

        Assert.True(w.Enter("70"));
    }

    // --- Steps 3 and 4: the amp knobs ---

    [Fact]
    public void BackboxKnob_PlaysBackbox_InstructionNamesSpeakerAndTheReference()
    {
        var w = ToBackboxKnob("76.5");

        Assert.Equal(WizardStep.BackboxKnob, w.Step);
        Assert.Equal(new CalibrationPlay([0, 1], false, Flat, null), w.Playing);
        Assert.Contains("Speaker", w.Instruction);
        Assert.Contains("76.5", w.Instruction);
        Assert.False(w.CanNext);
    }

    [Fact]
    public void RearKnob_PlaysRearExciters_InstructionNamesBackVolume()
    {
        var w = ToBackboxKnob();
        Type(w, "75");
        w.Next();

        Assert.Equal(WizardStep.RearKnob, w.Step);
        Assert.Equal(new CalibrationPlay([6, 7], false, Flat, null), w.Playing);
        Assert.Contains("Back volume", w.Instruction);
        Assert.Contains("75", w.Instruction);
    }

    [Theory]
    [InlineData("73", "good")]
    [InlineData("72", "good")]
    [InlineData("78", "good")]
    [InlineData("71.9", "software does the rest")]
    [InlineData("85", "software does the rest")]
    [InlineData("64.9", "Front volume")]
    [InlineData("85.1", "Front volume")]
    public void Knob_Verdicts(string text, string hint)
    {
        var w = ToBackboxKnob("75");

        Assert.True(w.Enter(text));
        Assert.Contains(hint, w.Hint);
        Assert.True(w.CanNext);

        w.Next();
        Assert.True(w.Enter(text));
        Assert.Contains(hint, w.Hint);
        Assert.True(w.CanNext);
    }

    // --- Step 5: fine trim ---

    [Fact]
    public void FineTrim_NineReadings_FrontBackboxRearThreeTimes()
    {
        var w = ToFineTrim();
        var played = new List<int[]>();
        var prompts = new List<string>();

        for (var i = 0; i < 9; i++)
        {
            Assert.False(w.CanNext);
            Assert.Equal(new CalibrationPlay(w.Playing!.Channels, false, Flat, null), w.Playing);
            played.Add(w.Playing!.Channels);
            prompts.Add(w.Prompt);
            Type(w, "75");
        }

        Assert.Equal([Front, Backbox, Rear, Front, Backbox, Rear, Front, Backbox, Rear], played);
        Assert.Contains("Front", prompts[0]);
        Assert.Contains("round 1 of 3", prompts[0]);
        Assert.Contains("Backbox", prompts[1]);
        Assert.Contains("Rear", prompts[2]);
        Assert.Contains("round 2 of 3", prompts[3]);
        Assert.Contains("round 3 of 3", prompts[8]);
        Assert.Null(w.Playing);
        Assert.Equal("", w.Prompt);
        Assert.True(w.CanNext);
        Assert.Empty(w.Choices);
    }

    [Fact]
    public void FineTrim_SpreadOfExactlyTwo_IsFine()
    {
        var w = ToFineTrim();

        Type(w, "75", "75", "75", "76", "75", "75", "77", "75", "75");

        Assert.True(w.CanNext);
    }

    [Fact]
    public void FineTrim_SpreadOverTwo_AsksOneExtraRound()
    {
        var w = ToFineTrim();

        Type(w, "75", "75", "75", "75", "75", "75", "78", "75", "75");

        Assert.False(w.CanNext);
        Assert.Contains("one more round", w.Hint);
        Assert.Contains("round 4", w.Prompt);
        Assert.Equal(Front, w.Playing!.Channels);

        Type(w, "75");
        Assert.Equal(Backbox, w.Playing!.Channels);
        Type(w, "75");
        Assert.Equal(Rear, w.Playing!.Channels);
        Type(w, "75");

        Assert.True(w.CanNext);   // the 78 is dropped
        Assert.Null(w.Playing);
        w.Next();
        Assert.Equal(Flat, w.Result);
    }

    [Fact]
    public void FineTrim_StillSpread_OffersRetryOnly()
    {
        var w = ToFineTrim();

        Type(w, "70", "75", "75", "74", "75", "75", "78", "75", "75", "82", "75", "75");

        Assert.Equal(["Retry"], w.Choices);
        Assert.False(w.CanNext);
        Assert.Null(w.Playing);
        Assert.Equal("", w.Prompt);
        Assert.False(w.Enter("75"));

        w.Choose("Retry");

        Assert.Empty(w.Choices);
        Assert.Contains("round 1 of 3", w.Prompt);
        Assert.Equal(Front, w.Playing!.Channels);
        Type(w, "75", "75", "75", "75", "75", "75", "75", "75", "75");
        Assert.True(w.CanNext);   // none of the old readings is left
    }

    // --- Step 6: check ---

    [Fact]
    public void Check_ShowsOldAndNew_PlaysWithNewTrial()
    {
        var w = ToCheck();

        Assert.Equal(New, w.Result);
        Assert.Contains("-12", w.Instruction);
        Assert.Contains("-3", w.Instruction);
        Assert.Contains("-2", w.Instruction);
        Assert.False(w.CanNext);

        Assert.Equal(new CalibrationPlay([4, 5], false, New, null), w.Playing);
        Type(w, "75");
        Assert.Equal(new CalibrationPlay([0, 1], false, New, null), w.Playing);
        Type(w, "75.5");
        Assert.Equal(new CalibrationPlay([6, 7], false, New, null), w.Playing);
    }

    [Fact]
    public void Check_Pass_GoesOn()
    {
        var w = ToCheck();

        Type(w, "75", "77", "76");

        Assert.True(w.CanNext);
        Assert.Null(w.Playing);
        Assert.Contains("passed", w.Hint);
        Assert.Equal(New, w.Result);
        w.Next();
        Assert.Equal(WizardStep.LeftRight, w.Step);
    }

    [Fact]
    public void Check_Fail_CorrectsOnceAndChecksAgain()
    {
        var w = ToCheck();

        Type(w, "75", "78", "75");   // front, backbox, rear: the backbox reads 3 dB louder

        var corrected = new GroupLevels(Backglass: -6, Rear: -2, Front: 0, Sub: 0);
        Assert.Equal(corrected, w.Result);
        Assert.Contains("corrected", w.Hint);
        Assert.Contains("-6", w.Instruction);
        Assert.False(w.CanNext);
        Assert.Empty(w.Choices);
        Assert.Equal(new CalibrationPlay([4, 5], false, corrected, null), w.Playing);

        Type(w, "75", "75", "75");

        Assert.True(w.CanNext);
        Assert.Equal(corrected, w.Result);
    }

    [Fact]
    public void Check_SecondFail_OffersKeepNewOrOld()
    {
        var w = ToCheck();

        Type(w, "75", "78", "75", "75", "78", "75");

        Assert.Equal(["Keep the new values", "Keep the old values"], w.Choices);
        Assert.False(w.CanNext);
        Assert.Null(w.Playing);
        Assert.Equal(new GroupLevels(Backglass: -6, Rear: -2, Front: 0, Sub: 0), w.Result);   // no second correction
    }

    [Fact]
    public void Check_KeepTheNewValues_ContinuesWithThem()
    {
        var w = ToCheck();
        Type(w, "75", "78", "75", "75", "78", "75");

        w.Choose("Keep the new values");

        Assert.Equal(WizardStep.LeftRight, w.Step);
        w.Choose("Skip");
        Assert.Equal(new GroupLevels(Backglass: -6, Rear: -2, Front: 0, Sub: 0), w.ToApply);
    }

    [Fact]
    public void Check_KeepTheOldValues_EndsWithNothingToApply()
    {
        var w = ToCheck();
        Type(w, "75", "78", "75", "75", "78", "75");

        w.Choose("Keep the old values");

        Assert.Equal(WizardStep.Done, w.Step);
        Assert.Null(w.ToApply);
        Assert.Null(w.Playing);
        Assert.Contains("old values", w.Instruction);
    }

    // --- Step 7: left / right ---

    [Fact]
    public void LeftRight_SixSpeakersInOrder_ShowsDifferences()
    {
        var w = ToLeftRight();
        var played = new List<int[]>();

        foreach (var reading in new[] { "70", "70", "72.5", "70", "70", "71" })
        {
            Assert.Equal(new CalibrationPlay(w.Playing!.Channels, false, New, null), w.Playing);
            Assert.False(w.CanNext);
            played.Add(w.Playing!.Channels);
            Type(w, reading);
        }

        Assert.Equal([[0], [1], [4], [5], [6], [7]], played);
        Assert.Contains("Backbox: even", w.Hint);
        Assert.Contains("Front exciters: left 2.5 dB louder than right", w.Hint);
        Assert.Contains("Rear exciters: even", w.Hint);
        Assert.Contains("mounting", w.Hint);
        Assert.Null(w.Playing);
        Assert.True(w.CanNext);
        w.Next();
        Assert.Equal(WizardStep.Done, w.Step);
        Assert.Equal(New, w.ToApply);
    }

    [Fact]
    public void LeftRight_RightLouder_SaysSo()
    {
        var w = ToLeftRight();

        Type(w, "70", "72");

        Assert.Contains("Backbox: right 2.0 dB louder than left", w.Hint);
    }

    [Fact]
    public void LeftRight_ReadingNearTheRoom_HintsUnreliable()
    {
        var w = ToLeftRight();   // room 40

        Assert.True(w.Enter("49"));
        Assert.Contains("unreliable", w.Hint);

        Assert.True(w.Enter("50"));
        Assert.Contains("unreliable", w.Hint);   // the pair still holds the 49

        Type(w, "60");
        Assert.DoesNotContain("unreliable", w.Hint);
    }

    [Fact]
    public void LeftRight_RepeatThePair_AsksThePairAgain()
    {
        var w = ToLeftRight();
        Type(w, "70", "70", "49");

        w.Choose("Repeat the pair");
        Assert.Equal([4], w.Playing!.Channels);

        Type(w, "72", "72");
        w.Choose("Repeat the pair");   // a finished pair: both readings again
        Assert.Equal([4], w.Playing!.Channels);

        Type(w, "72", "72", "70", "70");
        Assert.Contains("Front exciters: even", w.Hint);
        Assert.DoesNotContain("unreliable", w.Hint);
    }

    [Fact]
    public void LeftRight_Skip()
    {
        var w = ToLeftRight();

        Assert.Contains("Skip", w.Choices);
        w.Choose("Skip");

        Assert.Equal(WizardStep.Done, w.Step);
        Assert.Equal(New, w.ToApply);
    }

    // --- Step 8: done ---

    [Fact]
    public void Done_ToApplyIsTheResult_NothingPlays()
    {
        var w = ToLeftRight();
        w.Choose("Skip");

        Assert.Equal(New, w.ToApply);
        Assert.Null(w.Playing);
        Assert.Equal("", w.Prompt);
        Assert.False(w.CanNext);
        Assert.Empty(w.Choices);
        Assert.Contains("Set the overall loudness with Master on the amp. Presets and table adjustments were not changed. "
            + "Sub and shaker are not measured: set them by feel on their knobs.", w.Instruction);
    }

    [Fact]
    public void ToApply_IsNullBeforeDone()
    {
        var w = ToLeftRight();

        Assert.Equal(New, w.Result);
        Assert.Null(w.ToApply);
    }

    [Fact]
    public void Enter_WhenNoReadingIsAsked_ReturnsFalse()
    {
        var w = ToLeftRight();
        w.Choose("Skip");

        Assert.False(w.Enter("75"));
    }

    [Fact]
    public void Choose_WhatIsNotOffered_DoesNothing()
    {
        var w = ToFineTrim();

        w.Choose("Skip");
        w.Choose("Keep the old values");
        w.Choose("Retry");

        Assert.Equal(WizardStep.FineTrim, w.Step);
        Assert.Contains("round 1 of 3", w.Prompt);
    }

    // --- Back ---

    [Fact]
    public void Back_ClearsLaterReadings()
    {
        var w = ToFineTrim();
        Type(w, "70", "71");

        w.Back();
        Assert.Equal(WizardStep.RearKnob, w.Step);
        Assert.True(w.CanNext);   // its own reading is kept
        w.Next();

        Assert.Contains("Front", w.Prompt);
        Assert.Contains("round 1 of 3", w.Prompt);
        Type(w, "75", "75", "75", "75", "75", "75", "75", "75", "75");
        Assert.True(w.CanNext);
        w.Next();
        Assert.Equal(Flat, w.Result);   // the 70 and 71 are gone
    }

    [Fact]
    public void Back_ToLoudness_NewReferenceShowsInTheKnobSteps()
    {
        var w = ToBackboxKnob("75");
        Type(w, "75");
        w.Next();
        Assert.Equal(WizardStep.RearKnob, w.Step);

        w.Back();
        w.Back();
        Assert.Equal(WizardStep.Loudness, w.Step);
        Assert.NotEqual("", w.Prompt);
        Type(w, "80");
        w.Next();

        Assert.Contains("80", w.Instruction);
        Assert.False(w.CanNext);   // the old knob reading is gone
        Type(w, "80");
        w.Next();
        Assert.Contains("80", w.Instruction);
        Assert.False(w.CanNext);
    }

    [Fact]
    public void Back_FromCheck_ThenForward_ChecksFromTheStart()
    {
        var w = ToCheck();
        Type(w, "75", "78", "75", "75");   // one correction made, one reading of the second check

        w.Back();
        Assert.Equal(WizardStep.FineTrim, w.Step);
        Assert.Null(w.Result);
        Assert.Contains("round 1 of 3", w.Prompt);

        Type(w, "75", "78", "77", "75", "78", "77", "75", "78", "77");
        w.Next();
        Assert.Equal(New, w.Result);
        Type(w, "75", "78", "75");
        Assert.Contains("corrected", w.Hint);   // the correction is available again
    }

    [Fact]
    public void Back_FromDone_AfterKeepingTheOldValues_GoesToTheCheck()
    {
        var w = ToCheck();
        Type(w, "75", "78", "75", "75", "78", "75");
        w.Choose("Keep the old values");

        w.Back();

        Assert.Equal(WizardStep.Check, w.Step);
        Assert.Null(w.ToApply);
        Assert.Equal(New, w.Result);
        Assert.Equal(Front, w.Playing!.Channels);
    }

    [Fact]
    public void Back_FromDone_GoesToLeftRight_FromTheStart()
    {
        var w = ToLeftRight();
        Type(w, "70", "70", "70", "70", "70", "70");
        w.Next();

        w.Back();

        Assert.Equal(WizardStep.LeftRight, w.Step);
        Assert.Equal([0], w.Playing!.Channels);
        Assert.Null(w.ToApply);
    }

    [Fact]
    public void Back_WalksAllTheWayToPrepare()
    {
        var w = ToFineTrim();

        w.Back(); w.Back(); w.Back(); w.Back();
        Assert.Equal(WizardStep.Prepare, w.Step);
        Assert.False(w.CanBack);
        Assert.True(w.CanNext);   // the room reading is kept
        w.Back();
        Assert.Equal(WizardStep.Prepare, w.Step);
    }

    // --- Log ---

    [Fact]
    public void LogLines_HoldEveryAcceptedReadingAndTheResult()
    {
        var w = ToLeftRight();
        Type(w, "70", "70", "72.5", "70", "70", "71");

        var log = string.Join("\n", w.LogLines);
        Assert.Contains("Room: 40.0 dB", log);
        Assert.Contains("Reference (front exciters): 75.0 dB", log);
        Assert.Contains("Backbox knob: 75.0 dB", log);
        Assert.Contains("Rear exciter knob: 75.0 dB", log);
        Assert.Equal(3, w.LogLines.Count(l => l.StartsWith("Fine trim") && l.Contains("Backbox: 78.0 dB")));
        Assert.Contains("Medians: front 75.0, backbox 78.0, rear 77.0", log);
        Assert.Contains("Calibration old: backbox -12, front 0, rear 0; new: backbox -3, front 0, rear -2", log);
        Assert.Contains("Check: front 75.0, backbox 75.0, rear 75.0: passed", log);
        Assert.Contains("Left / right, front-left exciter: 72.5 dB", log);
        Assert.Contains("Front exciters: left 2.5 dB louder than right", log);
    }

    [Fact]
    public void LogLines_DoNotHoldRefusedEntries()
    {
        var w = Wizard();

        w.Enter("abc");

        Assert.Empty(w.LogLines);
    }
}
