namespace CabSound.Core;

/// <summary>
/// Switches Equalizer APO's config.txt between PinVol's and CabSound's level file
/// by changing only the Include line. Everything else in config.txt is left untouched.
/// </summary>
public static class EqApoConfigSwitcher
{
    private const string PinVolLine = "Include: PinVolSSF.txt";
    private const string CabSoundLine = "Include: " + CabSoundIncludeFile.FileName;

    public static string UseCabSound(string config)
    {
        if (config.Contains(CabSoundLine)) return config;
        if (config.Contains(PinVolLine)) return config.Replace(PinVolLine, CabSoundLine);

        var text = config.EndsWith("\n") ? config : config + "\r\n";
        return text + "Channel: all\r\n" + CabSoundLine + "\r\n";
    }

    public static string UsePinVol(string config) => config.Replace(CabSoundLine, PinVolLine);

    public static string ActiveOwner(string config) =>
        config.Contains(CabSoundLine) ? "CabSound" : config.Contains(PinVolLine) ? "PinVol" : "None";
}
