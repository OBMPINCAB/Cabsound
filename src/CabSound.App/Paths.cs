using System;
using System.IO;
using CabSound.Core;

namespace CabSound.App;

/// <summary>Where things live. CabSound's own data sits next to the exe.</summary>
public static class Paths
{
    public static string DataDir => AppContext.BaseDirectory;
    public static string DataFile => Path.Combine(DataDir, CabSoundDataFile.FileName);
    public static string Backups => Path.Combine(DataDir, "backups");
    public static string ParkedStartup => Path.Combine(Backups, "startup");

    public const string EqApoConfigDir = @"C:\Program Files\EqualizerAPO\config";
    public static string EqApoConfig => Path.Combine(EqApoConfigDir, "config.txt");
    public static string Include => Path.Combine(EqApoConfigDir, CabSoundIncludeFile.FileName);

    public const string PinVolDefaultDir = @"C:\Users\PINBALL\Desktop\PinVol-20251008";
}
