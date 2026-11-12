namespace CabSound.Core;

public enum LimitStep { Prepare, Front, Rear, Result }

/// <summary>
/// The exciter limit check's steps: by ear and feel, how low can the exciter low cut go before the
/// exciters rattle? Low noise plays on the front pair, then the rear pair, at the highest level a preset
/// plus a table can reach, while the cut steps from the safest choice to the most open
/// (<see cref="LowCutChoices.ProtectiveOrder"/>). The first Rattle ends a group: its limit is the step
/// before. The cabinet's limit is the more protective of the two (the exciter low cut is one setting for
/// both pairs). Only the rattle warning uses the result. No Windows code, no timers.
/// </summary>
public sealed class ExciterLimitCheck(GroupLevels calibration, int boostLimitDb)
{
    private static readonly IReadOnlyList<int?> Order = LowCutChoices.ProtectiveOrder;
    private static readonly int[] FrontChannels = [4, 5], RearChannels = [6, 7];

    private int _index;                    // the cut being judged, as a place in Order
    private int _frontIndex, _rearIndex;   // each group's limit, as a place in Order

    public LimitStep Step { get; private set; }

    /// <summary>The cut being judged (Front / Rear steps): null = two 90 Hz cuts, 0 = off, else Hz.</summary>
    public int? Cut => Order[_index];

    /// <summary>Valid once Front is done (null = two 90 Hz cuts).</summary>
    public int? FrontLimit => Order[_frontIndex];

    /// <summary>Valid on Result.</summary>
    public int? RearLimit => Order[_rearIndex];

    /// <summary>Valid on Result: the more protective of the two.</summary>
    public int? CabinetLimit => Order[Math.Min(_frontIndex, _rearIndex)];

    /// <summary>Rattle was pressed at the safest cut (150 Hz) in either group.</summary>
    public bool RattlesAtSafest { get; private set; }

    /// <summary>The highest level a preset plus a table can reach: the highest group at the boost limit.</summary>
    private GroupLevels Trial
    {
        get
        {
            var shift = boostLimitDb - Math.Max(calibration.Backglass, Math.Max(calibration.Rear, calibration.Front));
            return new GroupLevels(calibration.Backglass + shift, calibration.Rear + shift, calibration.Front + shift, 0);
        }
    }

    public CalibrationPlay? Playing => Step switch
    {
        LimitStep.Prepare => new CalibrationPlay(FrontChannels, false, Trial, null),
        LimitStep.Front => new CalibrationPlay(FrontChannels, true, Trial, Cut),
        LimitStep.Rear => new CalibrationPlay(RearChannels, true, Trial, Cut),
        _ => null,
    };

    public string Instruction => Step switch
    {
        LimitStep.Prepare =>
            "Turn Shaker volume down on the amp and note its position: the amp builds the shaker from the exciter "
            + "signal, so it would run hard and hide the exciters. This test is loud and low on purpose.\n\n"
            + "Noise plays on the front exciters. Set the volume slider below to the loudest you ever play, then press Next.",
        LimitStep.Front => GroupText("front exciters"),
        LimitStep.Rear => GroupText("rear exciters"),
        _ =>
            "Put Shaker volume back on the amp.\n\n"
            + "Save stores this limit. It changes only the \"(listen for rattle)\" warning: no preset and no table is changed.",
    };

    public string ResultText =>
        $"Lowest clean exciter cut: {Label(CabinetLimit)} (front {Label(FrontLimit)}, rear {Label(RearLimit)})"
        + (RattlesAtSafest ? "; even the safest cut rattles at this loudness" : "");

    /// <summary>Prepare → Front. Does nothing in the other steps.</summary>
    public void Next()
    {
        if (Step == LimitStep.Prepare) StartGroup(LimitStep.Front);
    }

    /// <summary>No rattle at this cut: the next, more open one is tried. Clean at Off: the limit is Off.</summary>
    public void Clean()
    {
        if (Step is not (LimitStep.Front or LimitStep.Rear)) return;
        if (_index < Order.Count - 1) _index++;
        else EndGroup(_index);
    }

    /// <summary>Rattle at this cut: the group's limit is the step before (at the safest cut: that cut, flagged).</summary>
    public void Rattle()
    {
        if (Step is not (LimitStep.Front or LimitStep.Rear)) return;
        if (_index == 0) RattlesAtSafest = true;
        EndGroup(Math.Max(0, _index - 1));
    }

    private void EndGroup(int limitIndex)
    {
        if (Step == LimitStep.Front)
        {
            _frontIndex = limitIndex;
            StartGroup(LimitStep.Rear);
        }
        else
        {
            _rearIndex = limitIndex;
            Step = LimitStep.Result;
        }
    }

    private void StartGroup(LimitStep step)
    {
        Step = step;
        _index = 0;
    }

    private static string GroupText(string group) =>
        $"Low noise plays on the {group}, with the exciter low cut shown below. Listen and feel.\n\n"
        + "Clean = no rattle or buzz: the next, lower cut is tried.\n"
        + "Rattle = an exciter rattles or buzzes: this pair is done.\n"
        + "Play again = the same step once more.";

    private static string Label(int? cut) => LowCutChoices.CabinetLabel(cut);
}
