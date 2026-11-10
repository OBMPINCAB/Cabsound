namespace CabSound.Core;

/// <summary>
/// Switches Equalizer APO's config.txt between PinVol's and CabSound's level file.
/// Changes the Include line, and turns the fixed "Channel: all" preamp (PinVol's headroom) off
/// while CabSound is active, because CabSound's include file handles headroom itself.
/// Everything else is left untouched, and switching back restores the file exactly.
/// </summary>
public static class EqApoConfigSwitcher
{
    private const string PinVolLine = "Include: PinVolSSF.txt";
    private const string CabSoundLine = "Include: " + CabSoundIncludeFile.FileName;
    private const string OffMark = "# Off while CabSound is active: ";

    public static string UseCabSound(string config)
    {
        var text = TurnOffAllChannelPreamps(config);
        if (text.Contains(CabSoundLine)) return text;
        if (text.Contains(PinVolLine)) return text.Replace(PinVolLine, CabSoundLine);

        text = text.EndsWith("\n") ? text : text + "\r\n";
        return text + "Channel: all\r\n" + CabSoundLine + "\r\n";
    }

    public static string UsePinVol(string config) =>
        config.Replace(CabSoundLine, PinVolLine).Replace(OffMark, "");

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
}
