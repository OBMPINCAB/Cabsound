using System.Text.RegularExpressions;

namespace CabSound.Core;

/// <summary>
/// Switches Equalizer APO's config.txt between PinVol's and CabSound's level file.
/// Changes the Include line, and turns the fixed "Channel: all" preamp (PinVol's headroom) off
/// while CabSound is active, because CabSound's include file handles headroom itself.
/// A Side/Rear jack swap (Copy line) above the Include is moved below it: the level file names the
/// channels as the tables use them (SL SR = front exciters), so the swap must come after the levels.
/// Everything else is left untouched, and switching back restores the file exactly.
/// </summary>
public static class EqApoConfigSwitcher
{
    private const string PinVolLine = "Include: PinVolSSF.txt";
    private const string CabSoundLine = "Include: " + CabSoundIncludeFile.FileName;
    private const string OffMark = "# Off while CabSound is active: ";
    private const string MovedMark = "# Moved below the levels while CabSound is active: ";
    private const string MovedBlock = "\r\n# Jack swap, moved here by CabSound (must come after the levels):";
    private static readonly Regex SideRearSwap = new(@"\bS[LR]\s*=\s*R[LR]\b", RegexOptions.IgnoreCase);

    public static string UseCabSound(string config)
    {
        var text = TurnOffAllChannelPreamps(config);
        if (text.Contains(CabSoundLine)) return MoveJackSwapsBelowInclude(text);
        if (text.Contains(PinVolLine)) return MoveJackSwapsBelowInclude(text.Replace(PinVolLine, CabSoundLine));

        text = text.EndsWith("\n") ? text : text + "\r\n";
        return MoveJackSwapsBelowInclude(text + "Channel: all\r\n" + CabSoundLine + "\r\n");
    }

    public static string UsePinVol(string config)
    {
        var moved = config.LastIndexOf(MovedBlock, StringComparison.Ordinal);
        var text = moved >= 0 ? config[..moved] : config;
        return text.Replace(CabSoundLine, PinVolLine).Replace(OffMark, "").Replace(MovedMark, "");
    }

    public static string ActiveOwner(string config) =>
        config.Contains(CabSoundLine) ? "CabSound" : config.Contains(PinVolLine) ? "PinVol" : "None";

    private static string TurnOffAllChannelPreamps(string config)
    {
        var lines = config.Split('\n');
        var channel = "all";
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i].Trim();
            if (line.StartsWith("Channel:")) channel = line["Channel:".Length..].Trim();
            else if (line.StartsWith("Preamp:") && channel.Equals("all", StringComparison.OrdinalIgnoreCase))
                lines[i] = OffMark + lines[i];
        }
        return string.Join('\n', lines);
    }

    /// <summary>Turns each swap line above the Include into a comment and adds the same lines as one block at the end.</summary>
    private static string MoveJackSwapsBelowInclude(string config)
    {
        var lines = config.Split('\n');
        var include = Array.FindIndex(lines, l => l.Trim() == CabSoundLine);
        var moved = new List<string>();
        for (var i = 0; i < include; i++)
        {
            var line = lines[i].Trim();
            if (!line.StartsWith("Copy:") || !SideRearSwap.IsMatch(line)) continue;
            moved.Add(line);
            lines[i] = MovedMark + lines[i];
        }
        return moved.Count == 0 ? config : string.Join('\n', lines) + MovedBlock + "\r\n" + string.Join("\r\n", moved);
    }
}
