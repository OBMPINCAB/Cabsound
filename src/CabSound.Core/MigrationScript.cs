using System.Text;
using System.Text.RegularExpressions;

namespace CabSound.Core;

/// <summary>What a table script says about the files it needs (comments are ignored).</summary>
public sealed record MigrationScript
{
    public IReadOnlyList<string> Roms { get; private init; } = [];
    public IReadOnlyList<string> Packs { get; private init; } = [];
    public IReadOnlyList<string> Literals { get; private init; } = [];
    public IReadOnlyList<string> MusicLiterals { get; private init; } = [];
    public IReadOnlyList<string> ComObjects { get; private init; } = [];
    public IReadOnlyList<string> FixedPaths { get; private init; } = [];
    public bool SavesValues { get; private init; }
    public bool NeedsRom { get; private init; }
    public bool PlaysMusic { get; private init; }

    private static readonly Regex Literal = new("\"([^\"]*)\"");
    private static readonly Regex Rom = Rx("\\bcGameName\\s*=\\s*\"([^\"]+)\"");
    private static readonly Regex PackName = Rx("\\b(?:cPuPPack|cPuPName|pGameName|PuPGameName|B2SName)\\s*=\\s*\"([^\"]+)\"");
    private static readonly Regex PackInit = Rx("\\.(?:B2SInit|Init)\\b[^\"]*(?:\"\"\\s*,\\s*)?\"([^\"]+)\"");
    private static readonly Regex PupObject = Rx("pup");
    private static readonly Regex Com = Rx("CreateObject\\s*\\(?\\s*\"([^\"]+)\"");
    private static readonly Regex Music = Rx("music");
    private static readonly Regex Load = Rx("\\bLoadValue\\b");
    private static readonly Regex PlayMusic = Rx("\\bPlayMusic\\b");
    private static readonly Regex Vpm = Rx("\\bLoadVPM\\w*");
    private static readonly Regex SubLine = Rx("^\\s*(?:(?:Public|Private)\\s+)?Sub\\b");
    private static readonly Regex DrivePath = Rx("^[a-z]:\\\\");

    private static Regex Rx(string pattern) => new(pattern, RegexOptions.IgnoreCase);

    public static MigrationScript Read(string script)
    {
        var lines = script.Split('\n').Select(WithoutComment).ToList();
        var literals = Found(lines, Literal);
        return new MigrationScript
        {
            Roms = Found(lines, Rom),
            Packs = Distinct(Found(lines, PackName).Concat(Found(lines.Where(l => PupObject.IsMatch(l)), PackInit))),
            Literals = literals,
            MusicLiterals = Found(lines.Where(l => Music.IsMatch(Literal.Replace(l, ""))), Literal),
            ComObjects = Found(lines, Com),
            FixedPaths = literals.Where(l => DrivePath.IsMatch(l)).ToList(),
            SavesValues = lines.Any(Load.IsMatch),
            PlaysMusic = lines.Any(PlayMusic.IsMatch),
            NeedsRom = lines.Any(l => Vpm.IsMatch(l) && !SubLine.IsMatch(l)),
        };
    }

    private static List<string> Found(IEnumerable<string> lines, Regex regex) =>
        Distinct(lines.SelectMany(l => regex.Matches(l)).Select(m => m.Groups[1].Value.Trim()).Where(v => v != ""));

    private static List<string> Distinct(IEnumerable<string> values) =>
        values.Distinct(StringComparer.OrdinalIgnoreCase).ToList();

    private static string WithoutComment(string line)
    {
        var inString = false;
        for (var i = 0; i < line.Length; i++)
        {
            if (line[i] == '"') inString = !inString;
            else if (line[i] == '\'' && !inString) return line[..i];
        }
        return line;
    }
}
