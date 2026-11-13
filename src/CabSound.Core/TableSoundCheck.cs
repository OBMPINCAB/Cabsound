using System.Text.RegularExpressions;

namespace CabSound.Core;

/// <summary>What the scanner needs to know about one sound of a table.</summary>
public sealed record SoundInfo(string Name, SoundOutput Output, int Channels, int Bits, bool IsWav);

public enum FindingKind
{
    StereoTableSound,    // stereo 16-bit table sound: make it mono
    StereoNotConverted,  // stereo table sound in a format the scanner can't convert (e.g. 24-bit)
    MissingSound,        // the script plays a sound the table doesn't have (silent)
    HitVolumeAdded,      // Vol(ball)+X: every hit at full volume; should be Vol(ball)*X
    UnplacedSound,       // table sound played without a front/rear position (all exciters equally)
    NoFrontRear,         // no PlaySound in the script uses a fade: nothing is placed front/rear (pre-SSF script)
    KnockerOnBackglass,  // knocker sound goes to the backbox, not the exciters/shaker
    LoudRoll,            // rolling volume multiplied by 5 or more: clips
}

/// <summary>Line = 1-based script line (0 = about the sound itself); Code = that line without its comment.</summary>
public sealed record SoundFinding(FindingKind Kind, string Sound, int Line = 0, string Code = "");

/// <summary>Sound checks for the SSF cabinet, from a table's script and sound list. Pure text checks: they flag, a person decides.</summary>
public static class TableSoundCheck
{
    private const RegexOptions Ci = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    // A call of something named *Sound*/*Snd* whose first argument is a string literal ("x" or ""x"" inside a timer string).
    private static readonly Regex SoundRef = new("""\b(?<fn>\w*(?:sound|snd)\w*)\s*\(?\s*(?<q>"{1,2})(?<name>[^",\s][^"]*)\k<q>(?<amp>\s*&)?""", Ci);
    // Played on purpose without a position: cabinet-level sounds (the shaker, nudges, coins, start button, tilt).
    private static readonly Regex CabinetSound = new("""nudge|coin|start_?button|shaker|tilt""", Ci);
    private static readonly Regex OuterPlay = new("""\b(?<fn>Play\w*Sound\w*|PlaySound\w*)\s*\(?\s*$""", Ci);
    private static readonly Regex SubStart = new("""^\s*(?:Public\s+|Private\s+)?(?:Sub|Function)\s+(?<name>\w+)""", Ci);
    private static readonly Regex SubEnd = new("""^\s*End\s+(?:Sub|Function)\b""", Ci);
    private static readonly Regex HitAdded = new("""\bVol\s*\([^()]*\)\s*\+\s*\w""", Ci);
    private static readonly Regex VolTimes = new("""\bVol\s*\((?:[^()]|\([^()]*\))*\)\s*\*\s*(?<k>\d+(?:\.\d+)?)""", Ci);

    public static IReadOnlyList<SoundFinding> Run(string script, IReadOnlyList<SoundInfo> sounds)
    {
        var findings = new List<SoundFinding>();
        foreach (var s in sounds.Where(s => s.Output == SoundOutput.Table && s.Channels == 2))
            findings.Add(new(s.IsWav && s.Bits == 16 ? FindingKind.StereoTableSound : FindingKind.StereoNotConverted, s.Name));

        var byName = new Dictionary<string, SoundInfo>(StringComparer.OrdinalIgnoreCase);
        foreach (var s in sounds) byName.TryAdd(s.Name, s);
        var lines = JoinContinuations(CodeLines(script));
        var placingSubs = PlacingSubs(lines);

        for (var i = 0; i < lines.Length; i++)
        {
            var code = lines[i];
            if (code.Length == 0) continue;
            void Add(FindingKind k, string sound = "") => findings.Add(new(k, sound, i + 1, code.Trim()));

            if (HitAdded.IsMatch(code)) Add(FindingKind.HitVolumeAdded);
            if (VolTimes.Matches(code).Any(m => double.Parse(m.Groups["k"].Value, System.Globalization.CultureInfo.InvariantCulture) >= 5))
                Add(FindingKind.LoudRoll);

            foreach (Match m in SoundRef.Matches(code))
            {
                var fn = m.Groups["fn"].Value;
                if (fn.Equals("StopSound", StringComparison.OrdinalIgnoreCase)) continue;
                var name = m.Groups["name"].Value;
                var built = m.Groups["amp"].Success;
                var sound = built ? sounds.FirstOrDefault(s => s.Name.StartsWith(name, StringComparison.OrdinalIgnoreCase))
                                  : byName.GetValueOrDefault(name);
                if (sound is null) { Add(FindingKind.MissingSound, built ? name + "*" : name); continue; }

                if (sound.Output == SoundOutput.Backglass && name.Contains("knock", StringComparison.OrdinalIgnoreCase))
                    Add(FindingKind.KnockerOnBackglass, sound.Name);

                if (fn.StartsWith("SoundFX", StringComparison.OrdinalIgnoreCase))
                {
                    var outer = OuterPlay.Match(code[..m.Index]);
                    if (!outer.Success) continue;
                    fn = outer.Groups["fn"].Value;
                }
                else if (!fn.StartsWith("Play", StringComparison.OrdinalIgnoreCase)) continue;

                var placed = code[m.Index..].Contains("fade", StringComparison.OrdinalIgnoreCase) || placingSubs.Contains(fn);
                if (!placed && sound.Output == SoundOutput.Table && !CabinetSound.IsMatch(sound.Name)) Add(FindingKind.UnplacedSound, sound.Name);
            }
        }

        var anyPlaySound = lines.Any(l => l.Contains("PlaySound", StringComparison.OrdinalIgnoreCase));
        var anyFade = lines.Any(l => l.Contains("PlaySound", StringComparison.OrdinalIgnoreCase) && l.Contains("Fade", StringComparison.OrdinalIgnoreCase));
        if (anyPlaySound && !anyFade) findings.Add(new(FindingKind.NoFrontRear, ""));
        return findings;
    }

    /// <summary>Script lines with comments removed (a ' outside a string starts a comment; "" inside a string toggles twice).</summary>
    public static string[] CodeLines(string script) =>
        script.Split('\n').Select(l => StripComment(l.TrimEnd('\r'))).ToArray();

    /// <summary>A line ending in " _" continues on the next: the joined statement stays on the first line number, the rest become empty.</summary>
    private static string[] JoinContinuations(string[] lines)
    {
        var result = (string[])lines.Clone();
        for (var i = 0; i < result.Length; i++)
        {
            var j = i;
            while (result[i].EndsWith('_') && j + 1 < result.Length)
            {
                result[i] = result[i][..^1] + " " + result[++j].Trim();
                result[j] = "";
            }
            i = j;
        }
        return result;
    }

    private static string StripComment(string line)
    {
        var inString = false;
        for (var i = 0; i < line.Length; i++)
        {
            if (line[i] == '"') inString = !inString;
            else if (line[i] == '\'' && !inString) return line[..i].TrimEnd();
        }
        if (line.TrimStart().StartsWith("Rem ", StringComparison.OrdinalIgnoreCase)) return "";
        return line;
    }

    /// <summary>Subs/Functions of the script whose body uses a fade (they place their sound front/rear).</summary>
    private static HashSet<string> PlacingSubs(string[] lines)
    {
        var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        string? current = null;
        var fades = false;
        foreach (var l in lines)
        {
            var start = SubStart.Match(l);
            if (start.Success) { current = start.Groups["name"].Value; fades = false; continue; }
            if (current is null) continue;
            if (l.Contains("Fade", StringComparison.OrdinalIgnoreCase)) fades = true;
            if (SubEnd.IsMatch(l)) { if (fades) result.Add(current); current = null; }
        }
        return result;
    }
}
