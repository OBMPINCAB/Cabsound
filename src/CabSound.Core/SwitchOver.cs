namespace CabSound.Core;

/// <summary>
/// Take-over of Equalizer APO's config.txt: from PinVol's or a hand-written file to CabSound's one
/// Include line. The old file is backed up first and kept (going back = copy it back by hand).
/// </summary>
public static class SwitchOver
{
    /// <summary>True when config.txt exists and isn't CabSound's managed file.</summary>
    public static bool NeedsTakeOver(string configPath) =>
        File.Exists(configPath) && !ManagedConfig.IsOurs(File.ReadAllText(configPath));

    /// <summary>
    /// Backs up config.txt, writes CabSound.txt next to it (the "System" levels, with the sound settings
    /// found in the old file), then the managed config.txt: in that order, so the Include never points
    /// at a missing file. Returns the data with those sound settings and the backup's path.
    /// </summary>
    public static CabSoundData TakeOver(string configPath, string backupDir, DateTime now, CabSoundData data, FoundConfig found)
    {
        var sound = found.Sound with { RattleWarned = data.SoundOrDefault.RattleWarned };
        var system = data.Tables.FirstOrDefault(t => t.Name == PinVolImport.SystemRow)
            ?? new TableLevel(PinVolImport.SystemRow, 100, 100, 0, 0, 0);
        var backup = SafeFileWriter.Backup(configPath, backupDir, now);

        SafeFileWriter.Write(Path.Combine(Path.GetDirectoryName(configPath)!, EqApoFile.FileName),
            EqApoFile.Build(system, data.Calibration, sound, data.SubConnected, data.SsfBoostLimitDb));
        SafeFileWriter.Write(configPath, ManagedConfig.Text);
        return data with { Sound = sound, SwitchOverBackup = backup };
    }
}
