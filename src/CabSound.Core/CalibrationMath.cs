using System.Globalization;
using System.Text.RegularExpressions;

namespace CabSound.Core;

/// <summary>
/// The arithmetic of the calibration wizard: typed phone-meter readings in, calibration values out.
/// Readings are dB with one decimal; calibration values are whole dB, 0 or lower, never below the floor.
/// </summary>
public static partial class CalibrationMath
{
    public const double MinReading = 30, MaxReading = 110, LimitDb = 2.0, FloorDb = -30;

    [GeneratedRegex(@"^[0-9]{1,3}(\.[0-9]+)?$")]
    private static partial Regex ReadingPattern();

    /// <summary>A typed reading: 30 to 110, comma or point, spaces around it allowed. null = not a valid reading.</summary>
    public static double? ParseReading(string? text)
    {
        var clean = (text ?? "").Trim().Replace(',', '.');
        if (!ReadingPattern().IsMatch(clean)) return null;
        if (!decimal.TryParse(clean, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number)) return null;
        var reading = (double)Math.Round(number, 1, MidpointRounding.AwayFromZero);
        return reading is >= MinReading and <= MaxReading ? reading : null;
    }

    /// <summary>Middle reading of three; of four, the one farthest out is dropped first.</summary>
    public static double Median(IReadOnlyList<double> readings) => ClosestThree(readings)[1];

    /// <summary>Highest minus lowest reading (of the same three readings as <see cref="Median"/>).</summary>
    public static double Spread(IReadOnlyList<double> readings)
    {
        var three = ClosestThree(readings);
        return OneDecimal(three[2] - three[0]);
    }

    /// <summary>Quietest group = 0; every other group is cut by how much louder it reads.</summary>
    public static GroupLevels NewCalibration(double backbox, double front, double rear)
    {
        var lowest = Math.Min(backbox, Math.Min(front, rear));
        return new GroupLevels(Floor(Whole(lowest - backbox)), Floor(Whole(lowest - rear)), Floor(Whole(lowest - front)), 0);
    }

    /// <summary>The three check readings are within the limit of each other.</summary>
    public static bool CheckPasses(double backbox, double front, double rear) =>
        Spread([backbox, front, rear]) <= LimitDb;

    /// <summary>One correction from the check readings: cut what reads louder, then shift so the highest is 0.</summary>
    public static GroupLevels Correct(GroupLevels trial, double backbox, double front, double rear)
    {
        var lowest = Math.Min(backbox, Math.Min(front, rear));
        var b = trial.Backglass + Whole(lowest - backbox);
        var f = trial.Front + Whole(lowest - front);
        var r = trial.Rear + Whole(lowest - rear);
        var highest = Math.Max(b, Math.Max(f, r));
        return trial with { Backglass = Floor(b - highest), Rear = Floor(r - highest), Front = Floor(f - highest) };
    }

    /// <summary>Left minus right of one speaker pair, one decimal. Positive = left is louder.</summary>
    public static double PairDifference(double left, double right) => OneDecimal(left - right);

    public static bool PairIsEven(double difference) => Math.Abs(difference) < LimitDb;

    private static double[] ClosestThree(IReadOnlyList<double> readings)
    {
        var sorted = readings.Order().ToArray();
        if (sorted.Length != 4) return sorted;
        // Farthest from the middle of the two centre values goes; on a tie the highest goes
        var middle = (sorted[1] + sorted[2]) / 2;
        return middle - sorted[0] > sorted[3] - middle ? sorted[1..] : sorted[..3];
    }

    private static int Whole(double db) => (int)Math.Round(OneDecimal(db), MidpointRounding.AwayFromZero);
    private static double OneDecimal(double db) => Math.Round(db, 1, MidpointRounding.AwayFromZero);
    private static int Floor(int db) => Math.Max(db, (int)FloorDb);
}
