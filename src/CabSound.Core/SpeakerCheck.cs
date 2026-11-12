namespace CabSound.Core;

public enum SpeakerStep { Prepare, Listen, Result }

/// <summary>
/// The speaker check's steps: the test sound plays on one speaker at a time, in the given order, and the
/// owner says where he heard it (or "not heard"). After the sixth answer the verdict is ready
/// (<see cref="SpeakerVerdict"/>). The order comes from outside (random in the app) so the place can't be
/// guessed. The groups play at their calibrated balance. No Windows code, no timers.
/// </summary>
public sealed class SpeakerCheck
{
    private readonly Dictionary<Speaker, Speaker?> _heard = [];
    private IReadOnlyList<Speaker> _order;
    private int _index;

    public SpeakerCheck(GroupLevels calibration, IReadOnlyList<Speaker> order)
    {
        _order = Checked(order);
        var highest = Math.Max(calibration.Backglass, Math.Max(calibration.Rear, calibration.Front));
        Trial = new GroupLevels(calibration.Backglass - highest, calibration.Rear - highest, calibration.Front - highest, 0);
    }

    public SpeakerStep Step { get; private set; }

    /// <summary>Which speaker of the six is playing (1..6); valid while listening.</summary>
    public int Number => _index + 1;

    /// <summary>The speaker playing; valid while listening.</summary>
    public Speaker Current => _order[_index];

    /// <summary>The calibration with its highest group at 0: what a table at 0 / 0 / 0 gets, before the headroom.</summary>
    public GroupLevels Trial { get; }

    /// <summary>The card channels that sound now: both backbox speakers to set the volume, then one speaker; null = silence.</summary>
    public int[]? PlayingOn => Step switch
    {
        SpeakerStep.Prepare => [Speakers.Channel(Speaker.BackboxLeft), Speakers.Channel(Speaker.BackboxRight)],
        SpeakerStep.Listen => [Speakers.Channel(Current)],
        _ => null,
    };

    /// <summary>Non-null on Result only.</summary>
    public SpeakerVerdict? Verdict => Step == SpeakerStep.Result ? SpeakerVerdict.From(_heard) : null;

    /// <summary>Prepare → the first speaker. Does nothing in the other steps.</summary>
    public void Next()
    {
        if (Step == SpeakerStep.Prepare) StartRun();
    }

    /// <summary>Where the playing speaker was heard (null = not heard); then the next one, or the result.</summary>
    public void Heard(Speaker? place)
    {
        if (Step != SpeakerStep.Listen) return;
        _heard[Current] = place;
        if (_index < _order.Count - 1) _index++;
        else Step = SpeakerStep.Result;
    }

    /// <summary>The previous speaker again (its answer is asked anew); at the first speaker, back to Prepare.</summary>
    public void Back()
    {
        if (Step != SpeakerStep.Listen) return;
        if (_index == 0) Step = SpeakerStep.Prepare;
        else _heard.Remove(_order[--_index]);
    }

    /// <summary>From the result: a new run in a new order.</summary>
    public void Again(IReadOnlyList<Speaker> order)
    {
        if (Step != SpeakerStep.Result) return;
        _order = Checked(order);
        StartRun();
    }

    private void StartRun()
    {
        _heard.Clear();
        _index = 0;
        Step = SpeakerStep.Listen;
    }

    private static IReadOnlyList<Speaker> Checked(IReadOnlyList<Speaker> order) =>
        order.Count == Speakers.All.Count && order.Distinct().Count() == order.Count
            ? order.ToList()
            : throw new ArgumentException("The order must hold each of the six speakers once", nameof(order));
}
