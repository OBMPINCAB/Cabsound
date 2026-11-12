namespace CabSound.Core;

/// <summary>
/// Makes loaded data ready for presets. The first time (no presets saved): six presets whose low cuts
/// are the cabinet's old low-cut setting, every table on the first one, and the boost limit goes to 6
/// (so preset + table adjustment can reach +6). Every time: the list is repaired to six usable presets
/// and each table points at one of them. Table levels, volumes and own low cuts are never touched.
/// </summary>
public static class PresetMigration
{
    public const int BoostLimitDb = 6;

    public static (CabSoundData Data, bool FirstTime) Apply(CabSoundData data)
    {
        var firstTime = data.Presets is null;
        var sound = data.SoundOrDefault;
        var presets = Presets.Normalize(data.Presets,
            LowCutChoices.Cabinet(sound, LowCutGroup.Backbox), LowCutChoices.Cabinet(sound, LowCutGroup.Exciters));
        return (data with
        {
            Presets = presets,
            SsfBoostLimitDb = firstTime ? BoostLimitDb : data.SsfBoostLimitDb,
            Tables = [.. data.Tables.Select(t => t with { Preset = Presets.Index(t.Preset) })],
        }, firstTime);
    }
}
