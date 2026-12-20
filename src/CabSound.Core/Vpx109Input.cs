namespace CabSound.Core;

/// <summary>Reads VPX 10.9's key assignments ("Mapping.LeftFlipper = Key;225"; "|" = or, "&amp;" = together).</summary>
public static class Vpx109Input
{
    private const string Prefix = "Mapping.";

    /// <summary>10.9's action -> 10.8's setting name, for the keys the on-screen menu uses.</summary>
    private static readonly Dictionary<string, string> MenuNames = new()
    {
        ["LeftFlipper"] = "LFlipKey", ["RightFlipper"] = "RFlipKey", ["LeftMagna"] = "LMagnaSave",
        ["RightMagna"] = "RMagnaSave", ["Start"] = "StartGameKey", ["Pause"] = "PauseKey",
    };

    public static List<ReservedInput> Read(string iniText)
    {
        var result = new List<ReservedInput>();
        foreach (var line in iniText.Split('\n').Select(l => l.Trim()).Where(l => l.StartsWith(Prefix)))
        {
            var eq = line.IndexOf('=');
            if (eq < 0) continue;
            var action = line[Prefix.Length..eq].Trim();
            var name = MenuNames.GetValueOrDefault(action, action);
            foreach (var input in line[(eq + 1)..].Split('|').Select(i => i.Trim()).Where(i => !i.Contains('&')))
                if (input.Split(';') is ["Key", var code] && int.TryParse(code, out var scancode) && SdlKeys.ToVirtualKey(scancode) is int vk)
                    result.Add(new ReservedInput(InputId.Key(vk), "VPX", name));
        }
        return result;
    }
}

/// <summary>VPX 10.9 stores keys as SDL scancodes; Windows uses virtual-key codes.</summary>
public static class SdlKeys
{
    private static readonly Dictionary<int, int> Map = Build();

    public static int? ToVirtualKey(int scancode) => Map.TryGetValue(scancode, out var vk) ? vk : null;

    private static Dictionary<int, int> Build()
    {
        var m = new Dictionary<int, int>
        {
            [40] = 0x0D, [41] = 0x1B, [42] = 0x08, [43] = 0x09, [44] = 0x20, [45] = 0xBD, [46] = 0xBB, [47] = 0xDB, [48] = 0xDD,
            [49] = 0xDC, [51] = 0xBA, [52] = 0xDE, [53] = 0xC0, [54] = 0xBC, [55] = 0xBE, [56] = 0xBF, [57] = 0x14,
            [70] = 0x2C, [71] = 0x91, [72] = 0x13, [73] = 0x2D, [74] = 0x24, [75] = 0x21, [76] = 0x2E, [77] = 0x23, [78] = 0x22,
            [79] = 0x27, [80] = 0x25, [81] = 0x28, [82] = 0x26,
            [83] = 0x90, [84] = 0x6F, [85] = 0x6A, [86] = 0x6D, [87] = 0x6B, [88] = 0x0D, [98] = 0x60, [99] = 0x6E,
            [224] = 0xA2, [225] = 0xA0, [226] = 0xA4, [227] = 0x5B, [228] = 0xA3, [229] = 0xA1, [230] = 0xA5, [231] = 0x5C,
        };
        for (var i = 0; i < 26; i++) m[4 + i] = 'A' + i;
        for (var i = 0; i < 9; i++) m[30 + i] = '1' + i;
        m[39] = '0';
        for (var i = 0; i < 12; i++) m[58 + i] = 0x70 + i;  // F1-F12
        for (var i = 0; i < 9; i++) m[89 + i] = 0x61 + i;   // numpad 1-9
        return m;
    }
}
