namespace CabSound.Core;

/// <summary>
/// Moves Equalizer APO's config.txt from PinVol to CabSound and back. The backup is taken only
/// while config.txt isn't CabSound's yet, so a restart (or crash) never replaces the original.
/// </summary>
public static class SwitchOver
{
    public static CabSoundData TakeOver(string configPath, string backupDir, DateTime now, CabSoundData data)
    {
        var text = File.ReadAllText(configPath);
        if (EqApoConfigSwitcher.ActiveOwner(text) != "CabSound")
            data = data with { SwitchOverBackup = SafeFileWriter.Backup(configPath, backupDir, now) };

        var switched = EqApoConfigSwitcher.UseCabSound(text);
        if (switched != text) SafeFileWriter.Write(configPath, switched);
        return data;
    }

    public static CabSoundData RollBack(string configPath, CabSoundData data)
    {
        var original = data.SwitchOverBackup is { } backup && File.Exists(backup)
            ? File.ReadAllText(backup)
            : EqApoConfigSwitcher.UsePinVol(File.ReadAllText(configPath));
        SafeFileWriter.Write(configPath, original);
        return data with { SwitchOverBackup = null };
    }
}
