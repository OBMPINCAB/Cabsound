using System.Globalization;

namespace CabSound.Core;

public enum WizardStep { Prepare, Loudness, BackboxKnob, RearKnob, FineTrim, Check, LeftRight, Done }

/// <summary>
/// The calibration wizard's steps: which step, what plays, what is asked, and what the typed phone-meter
/// readings lead to. Goal: backbox, front exciters and rear exciters read the same at the playing position.
/// The amp knobs do the coarse work (steps 3 and 4), the fine trim computes the small rest, the check
/// verifies it. Nothing here touches Windows, files or the clock: the window shows this state and passes
/// on what the owner types and clicks.
/// Going back restarts the multi-reading steps, so old readings never mix with new ones.
/// </summary>
public sealed class CalibrationWizard(GroupLevels oldCalibration)
{
    public const string Retry = "Retry", KeepNew = "Keep the new values", KeepOld = "Keep the old values",
        Skip = "Skip", RepeatPair = "Repeat the pair";

    const double TargetDb = 75, MinReference = 65, MaxReference = 85, AboveRoom = 10, KnobGood = 3, KnobFar = 10;
    const string NotAReading = "That is not a meter reading: type a number from 30 to 110, for example 74.5.";

    private static readonly GroupLevels Flat = new(0, 0, 0, 0);

    /// <summary>The groups in the order they are measured: the front exciters are the reference.</summary>
    private static readonly (string Name, string Short, int[] Channels)[] Groups =
        [("Front exciters", "front", [4, 5]), ("Backbox", "backbox", [0, 1]), ("Rear exciters", "rear", [6, 7])];

    private static readonly (string Name, int Channel)[] Speakers =
    [
        ("backbox left", 0), ("backbox right", 1), ("front-left exciter", 4), ("front-right exciter", 5),
        ("rear-left exciter", 6), ("rear-right exciter", 7),
    ];

    private static readonly string[] Pairs = ["Backbox", "Front exciters", "Rear exciters"];

    private double? _room, _reference, _backboxKnob, _rearKnob;
    private readonly List<double> _trim = [];    // as typed: front, backbox, rear, front, ...
    private int _trimRounds = 3;
    private readonly List<double> _check = [];   // front, backbox, rear
    private bool _corrected, _checkPassed, _checkFailed, _keepOld;
    private readonly List<double> _sides = [];   // the six speakers, in the order of Speakers
    private readonly List<string> _log = [];

    public WizardStep Step { get; private set; }

    /// <summary>Why the last entry was refused, or the step's verdict.</summary>
    public string? Hint { get; private set; }

    /// <summary>The new calibration, from the check on.</summary>
    public GroupLevels? Result { get; private set; }

    /// <summary>Only on Done: the calibration to save; null there = "keep the old values".</summary>
    public GroupLevels? ToApply => Step == WizardStep.Done && !_keepOld ? Result : null;

    /// <summary>Every accepted reading and every verdict, in order (for CabSound.log).</summary>
    public IReadOnlyList<string> LogLines => _log;

    /// <summary>What sounds now; null = silence.</summary>
    public CalibrationPlay? Playing => Step switch
    {
        WizardStep.Loudness => Level(Groups[0].Channels, Flat),
        WizardStep.BackboxKnob => Level(Groups[1].Channels, Flat),
        WizardStep.RearKnob => Level(Groups[2].Channels, Flat),
        WizardStep.FineTrim when TrimAsking => Level(Groups[_trim.Count % 3].Channels, Flat),
        WizardStep.Check when CheckAsking => Level(Groups[_check.Count].Channels, Result ?? Flat),
        WizardStep.LeftRight when _sides.Count < 6 => Level([Speakers[_sides.Count].Channel], Result ?? Flat),
        _ => null,
    };

    /// <summary>Which reading is asked now; "" = none.</summary>
    public string Prompt => Step switch
    {
        WizardStep.Prepare => "Room reading",
        WizardStep.Loudness => "Front exciters reading",
        WizardStep.BackboxKnob => "Backbox reading",
        WizardStep.RearKnob => "Rear exciters reading",
        WizardStep.FineTrim when TrimAsking => $"{Groups[_trim.Count % 3].Name}, round {_trim.Count / 3 + 1} of {_trimRounds}",
        WizardStep.Check when CheckAsking => $"{Groups[_check.Count].Name}, check reading",
        WizardStep.LeftRight when _sides.Count < 6 => $"Reading of the {Speakers[_sides.Count].Name}",
        _ => "",
    };

    public bool CanNext => Step switch
    {
        WizardStep.Prepare => _room is not null,
        WizardStep.Loudness => _reference is not null,
        WizardStep.BackboxKnob => _backboxKnob is not null,
        WizardStep.RearKnob => _rearKnob is not null,
        WizardStep.FineTrim => !TrimAsking && TrimIsSteady,
        WizardStep.Check => _checkPassed,
        WizardStep.LeftRight => _sides.Count == 6,
        _ => false,
    };

    public bool CanBack => Step != WizardStep.Prepare;

    /// <summary>Extra buttons of the step, besides Back / Next / Cancel.</summary>
    public IReadOnlyList<string> Choices => Step switch
    {
        WizardStep.FineTrim when !TrimAsking && !TrimIsSteady => [Retry],
        WizardStep.Check when _checkFailed => [KeepNew, KeepOld],
        WizardStep.LeftRight when _sides.Count == 0 => [Skip],
        WizardStep.LeftRight when _sides.Count < 6 => [RepeatPair, Skip],
        WizardStep.LeftRight => [RepeatPair],
        _ => [],
    };

    public string Instruction => Step switch
    {
        WizardStep.Prepare =>
            "Set the meter app to A-weighting and Slow. Stand at the playing position and hold the phone at head height, "
            + "pointing at the playfield: the same spot for every reading. Keep the room quiet; close or mute Popper.\n\n"
            + "Nothing plays now. Type the room reading and press Enter.",
        WizardStep.Loudness =>
            "Noise plays on the front exciters: they are the reference. Raise the volume slider below until the meter shows "
            + $"about {TargetDb:0} dB, then type the reading and press Enter.",
        WizardStep.BackboxKnob => KnobText("the backbox", "Speaker"),
        WizardStep.RearKnob => KnobText("the rear exciters", "Back volume"),
        WizardStep.FineTrim =>
            "Fine trim: three rounds of front exciters, backbox, rear exciters. Leave the amp and the slider as they are now. "
            + "Each group plays until you type its reading and press Enter; then the next group plays.",
        WizardStep.Check =>
            "Calibration, old → new:\n"
            + $"Backbox {Whole(oldCalibration.Backglass)} → {Whole(Result?.Backglass)} dB\n"
            + $"Front exciters {Whole(oldCalibration.Front)} → {Whole(Result?.Front)} dB\n"
            + $"Rear exciters {Whole(oldCalibration.Rear)} → {Whole(Result?.Rear)} dB\n\n"
            + "Each group now plays with the new values. Type the three readings: they should be within 2 dB of each other.",
        WizardStep.LeftRight =>
            "Optional check, nothing is changed: one speaker plays at a time (backbox left, backbox right, front-left exciter, "
            + "front-right, rear-left, rear-right). Type each reading and press Enter. Skip leaves this step out.",
        _ when _keepOld => "The old values are kept: nothing is changed. Close this window.",
        _ =>
            "Apply saves the new calibration: "
            + $"backbox {Whole(Result?.Backglass)} dB, front exciters {Whole(Result?.Front)} dB, rear exciters {Whole(Result?.Rear)} dB.\n\n"
            + "Set the overall loudness with Master on the amp. Presets and table adjustments were not changed. "
            + "Sub and shaker are not measured: set them by feel on their knobs.",
    };

    /// <summary>A typed reading; false = refused (see Hint), or no reading is asked now.</summary>
    public bool Enter(string? text)
    {
        if (Prompt == "") return false;
        if (CalibrationMath.ParseReading(text) is not { } reading)
        {
            Hint = NotAReading;
            return false;
        }
        return Step switch
        {
            WizardStep.Prepare => EnterRoom(reading),
            WizardStep.Loudness => EnterReference(reading),
            WizardStep.BackboxKnob => EnterKnob(reading, "Backbox knob", ref _backboxKnob),
            WizardStep.RearKnob => EnterKnob(reading, "Rear exciter knob", ref _rearKnob),
            WizardStep.FineTrim => EnterTrim(reading),
            WizardStep.Check => EnterCheck(reading),
            _ => EnterSide(reading),
        };
    }

    public void Next()
    {
        if (!CanNext) return;
        if (Step == WizardStep.FineTrim)
            _log.Add($"Medians: front {Db(TrimMedian(0))}, backbox {Db(TrimMedian(1))}, rear {Db(TrimMedian(2))}");
        Go(Step + 1);
    }

    public void Back()
    {
        if (!CanBack) return;
        // The reading of the step being left goes; the one of the step arrived at stays and can be typed again
        switch (Step)
        {
            case WizardStep.Loudness: _reference = null; break;
            case WizardStep.BackboxKnob: _backboxKnob = null; break;
            case WizardStep.RearKnob: _rearKnob = null; break;
        }
        Go(Step == WizardStep.Done && _keepOld ? WizardStep.Check : Step - 1);
    }

    /// <summary>One of <see cref="Choices"/>; anything else does nothing.</summary>
    public void Choose(string choice)
    {
        if (!Choices.Contains(choice)) return;
        switch (choice)
        {
            case Retry:
                Go(WizardStep.FineTrim);
                break;
            case KeepNew:
                _log.Add("Check failed twice: the new values are kept");
                Go(WizardStep.LeftRight);
                break;
            case KeepOld:
                _log.Add("Check failed twice: the old values are kept");
                Go(WizardStep.Done);
                _keepOld = true;
                break;
            case Skip:
                _log.Add("Left / right check skipped");
                Go(WizardStep.Done);
                break;
            case RepeatPair:
                // In the middle of a pair: its first reading again; after a pair: both again
                _sides.RemoveRange(_sides.Count - (_sides.Count % 2 == 1 ? 1 : 2), _sides.Count % 2 == 1 ? 1 : 2);
                Hint = SidesHint();
                break;
        }
    }

    /// <summary>Arrives at a step, from either side. The multi-reading steps always start from their first reading.</summary>
    private void Go(WizardStep step)
    {
        Step = step;
        Hint = null;
        switch (step)
        {
            case WizardStep.FineTrim:
                _trim.Clear();
                _trimRounds = 3;
                Result = null;
                break;
            case WizardStep.Check:
                _check.Clear();
                _corrected = _checkPassed = _checkFailed = _keepOld = false;
                Result = CalibrationMath.NewCalibration(backbox: TrimMedian(1), front: TrimMedian(0), rear: TrimMedian(2));
                _log.Add($"Calibration old: {Values(oldCalibration)}; new: {Values(Result.Value)}");
                break;
            case WizardStep.LeftRight:
                _sides.Clear();
                _keepOld = false;
                break;
        }
    }

    private bool EnterRoom(double reading)
    {
        _room = reading;
        Hint = $"Room: {Db(reading)} dB.";
        _log.Add($"Room: {Db(reading)} dB");
        return true;
    }

    private bool EnterReference(double reading)
    {
        var refusal =
            reading < MinReference ? $"{Db(reading)} dB is too quiet: raise the slider (louder) until the meter shows about {TargetDb:0} dB."
            : reading > MaxReference ? $"{Db(reading)} dB is too loud: lower the slider (quieter) until the meter shows about {TargetDb:0} dB."
            : reading < _room + AboveRoom ? $"The reading must be at least {AboveRoom:0} dB above the room ({Db(_room ?? 0)} dB): raise the slider, or make the room quieter."
            : null;
        if (refusal is not null)
        {
            Hint = refusal;
            return false;
        }
        _reference = reading;
        Hint = $"Reference: {Db(reading)} dB. Leave the slider here from now on.";
        _log.Add($"Reference (front exciters): {Db(reading)} dB");
        return true;
    }

    private bool EnterKnob(double reading, string name, ref double? slot)
    {
        slot = reading;
        var off = CalibrationMath.PairDifference(reading, _reference ?? reading);
        var verdict =
            Math.Abs(off) <= KnobGood ? "good"
            : Math.Abs(off) <= KnobFar ? "accepted, the software does the rest"
            : $"more than {KnobFar:0} dB off: turn Front volume on the amp {(off < 0 ? "down" : "up")} and go back to step 2, "
              + "or go on (the software cut gets large)";
        Hint = $"{Db(reading)} dB, reference {Db(_reference ?? reading)} dB: {verdict}.";
        _log.Add($"{name}: {Db(reading)} dB ({verdict})");
        return true;
    }

    private bool EnterTrim(double reading)
    {
        _log.Add($"Fine trim round {_trim.Count / 3 + 1}, {Groups[_trim.Count % 3].Name}: {Db(reading)} dB");
        _trim.Add(reading);
        Hint = null;
        if (TrimAsking) return true;

        var spreads = $"spread front {Db(TrimSpread(0))}, backbox {Db(TrimSpread(1))}, rear {Db(TrimSpread(2))} dB";
        if (TrimIsSteady) Hint = $"Readings are steady ({spreads}).";
        else if (_trimRounds == 3)
        {
            _trimRounds = 4;
            Hint = $"The readings of a group differ by more than 2 dB ({spreads}): one more round.";
        }
        else Hint = $"The readings still differ by more than 2 dB ({spreads}): the phone moved, or the room was not quiet. Retry this step, or Cancel.";
        _log.Add($"Fine trim after {_trim.Count / 3} rounds: {spreads}");
        return true;
    }

    private bool EnterCheck(double reading)
    {
        _check.Add(reading);
        Hint = null;
        if (CheckAsking) return true;

        var (front, backbox, rear) = (_check[0], _check[1], _check[2]);
        var readings = $"front {Db(front)}, backbox {Db(backbox)}, rear {Db(rear)}";
        if (CalibrationMath.CheckPasses(backbox, front, rear))
        {
            _checkPassed = true;
            Hint = "Check passed: the three groups are within 2 dB.";
            _log.Add($"Check: {readings}: passed");
        }
        else if (!_corrected)
        {
            _corrected = true;
            Result = CalibrationMath.Correct(Result ?? Flat, backbox, front, rear);
            _check.Clear();
            Hint = "The groups were more than 2 dB apart: the values are corrected (see above). Type the three readings again.";
            _log.Add($"Check: {readings}: failed, corrected to {Values(Result.Value)}");
        }
        else
        {
            _checkFailed = true;
            Hint = "Still more than 2 dB apart. Keep the new values anyway, or keep the old values (nothing is changed).";
            _log.Add($"Check: {readings}: failed again");
        }
        return true;
    }

    private bool EnterSide(double reading)
    {
        _log.Add($"Left / right, {Speakers[_sides.Count].Name}: {Db(reading)} dB");
        _sides.Add(reading);
        if (_sides.Count % 2 == 0) _log.Add(PairLine(_sides.Count / 2 - 1));
        Hint = SidesHint();
        return true;
    }

    /// <summary>The finished pairs' differences, and a warning when the pair in hand has a reading near the room's.</summary>
    private string? SidesHint()
    {
        if (_sides.Count == 0) return null;
        var lines = Enumerable.Range(0, _sides.Count / 2).Select(PairLine).ToList();
        if (Enumerable.Range(0, _sides.Count / 2).Any(p => !CalibrationMath.PairIsEven(PairDifference(p))))
            lines.Add("2 dB or more: check that speaker's mounting and wiring first, and tell Claude (a correction per speaker is not built yet).");
        var pairInHand = _sides.Skip((_sides.Count - 1) / 2 * 2).Take(2);
        if (pairInHand.Any(r => r < _room + AboveRoom))
            lines.Add($"A reading less than {AboveRoom:0} dB above the room ({Db(_room ?? 0)} dB) is unreliable: raise the slider and repeat the pair.");
        return lines.Count == 0 ? null : string.Join("\n", lines);
    }

    private double PairDifference(int pair) => CalibrationMath.PairDifference(_sides[pair * 2], _sides[pair * 2 + 1]);

    private string PairLine(int pair)
    {
        var difference = PairDifference(pair);
        return CalibrationMath.PairIsEven(difference) ? $"{Pairs[pair]}: even"
            : difference > 0 ? $"{Pairs[pair]}: left {Db(difference)} dB louder than right"
            : $"{Pairs[pair]}: right {Db(-difference)} dB louder than left";
    }

    private bool TrimAsking => _trim.Count < _trimRounds * 3;
    private bool CheckAsking => _check.Count < 3;
    private bool TrimIsSteady => Enumerable.Range(0, 3).All(g => TrimSpread(g) <= CalibrationMath.LimitDb);

    /// <summary>One group's fine-trim readings (0 front, 1 backbox, 2 rear).</summary>
    private List<double> TrimOf(int group) => _trim.Where((_, i) => i % 3 == group).ToList();
    private double TrimMedian(int group) => CalibrationMath.Median(TrimOf(group));
    private double TrimSpread(int group) => CalibrationMath.Spread(TrimOf(group));

    private string KnobText(string group, string knob) =>
        $"Noise plays on {group}. Turn {knob} on the amp until the meter shows about {Db(_reference ?? TargetDb)} dB, "
        + "then type the reading you reached and press Enter. Do not move the slider.";

    private static CalibrationPlay Level(int[] channels, GroupLevels trial) => new(channels, false, trial, null);

    private static string Values(GroupLevels c) => $"backbox {Whole(c.Backglass)}, front {Whole(c.Front)}, rear {Whole(c.Rear)}";
    private static string Whole(int? db) => (db ?? 0).ToString("+0;-0;0", CultureInfo.InvariantCulture);
    private static string Db(double db) => db.ToString("0.0", CultureInfo.InvariantCulture);
}
