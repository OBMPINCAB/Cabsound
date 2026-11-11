using Microsoft.Win32;

namespace CabSound.Platform;

public enum EqApoStatus { NotInstalled, NotOnDevice, Active }

/// <summary>
/// Is Equalizer APO installed, and switched on for the given sound card? (A Windows update can
/// silently switch it off.) Reads the registry only.
/// </summary>
public static class EqApoCheck
{
    public const string ConfiguratorPath = @"C:\Program Files\EqualizerAPO\Configurator.exe";
    private const string ApoClsid = "{EC1CC9CE-FAED-4822-828A-82A81A6F018F}";
    private const string RenderKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\MMDevices\Audio\Render";

    public static EqApoStatus Status(string deviceId)
    {
        using var hklm = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
        using (var apo = hklm.OpenSubKey(@"SOFTWARE\EqualizerAPO"))
            if (apo is null) return EqApoStatus.NotInstalled;

        // Endpoint ID looks like "{0.0.0.00000000}.{guid}"; the registry key is the {guid} part
        var guid = deviceId[(deviceId.LastIndexOf('.') + 1)..];
        using var fx = hklm.OpenSubKey($@"{RenderKey}\{guid}\FxProperties");
        if (fx is null) return EqApoStatus.NotOnDevice;

        var found = fx.GetValueNames().Select(n => fx.GetValue(n)).Any(v => v switch
        {
            string s => s.Contains(ApoClsid, StringComparison.OrdinalIgnoreCase),
            string[] list => list.Any(s => s.Contains(ApoClsid, StringComparison.OrdinalIgnoreCase)),
            _ => false,
        });
        return found ? EqApoStatus.Active : EqApoStatus.NotOnDevice;
    }
}
