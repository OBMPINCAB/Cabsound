using System.Management;
using CabSound.Core;

namespace CabSound.Platform;

/// <summary>Finds which table is running by reading VPX / Future Pinball / Popper command lines.</summary>
public static class TableWatcher
{
    private const string Query =
        "SELECT Name, CommandLine FROM Win32_Process WHERE Name LIKE 'VPinballX%' " +
        "OR Name = 'Future Pinball.exe' OR Name = 'PinUpMenu.exe'";

    /// <summary>Current key: a running table wins over Popper; "System" when nothing is running.</summary>
    public static string CurrentKey()
    {
        var keys = new List<string>();
        using var searcher = new ManagementObjectSearcher(Query);
        foreach (var p in searcher.Get())
        {
            var key = TableKeyResolver.FromProcess(
                p["Name"]?.ToString() ?? "", p["CommandLine"]?.ToString() ?? "");
            if (key is not null) keys.Add(key);
        }

        return keys.FirstOrDefault(k => k.StartsWith("VP.") || k.StartsWith("FP."))
            ?? keys.FirstOrDefault(k => k != "PinUP Popper")
            ?? keys.FirstOrDefault()
            ?? "System";
    }
}
