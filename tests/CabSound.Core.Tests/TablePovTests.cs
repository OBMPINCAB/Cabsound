using System.Text;
using CabSound.Core;
using Xunit;

namespace CabSound.Core.Tests;

/// <summary>One table's cabinet view (POV) for another table, adjusted to that table's playfield size.</summary>
public class TablePovTests
{
    private const string Reference = """
        [Player]
        EmissionScale = 0.7
        ScreenPlayerY = -17.946764
        ScreenPlayerZ = 49.880154
        CabinetAutofitMode = 0
        [TableOverride]
        ToneMapper = 2
        ViewCabMode = 2
        ViewCabScaleX = 1.200000
        ViewCabScaleY = 1.100000
        ViewCabScaleZ = 0.970536
        ViewCabVOfs = -6.866386
        ViewCabFOV =
        """;

    private static readonly PlayfieldSize Big = new(1024, 2350);

    private static string Apply(string table, PlayfieldSize? size = null) =>
        TablePov.Apply(Reference, Big, table, size ?? Big);

    private static string? Value(string ini, string section, string key)
    {
        var current = "";
        foreach (var l in ini.Split('\n').Select(l => l.Trim()))
        {
            if (l.StartsWith('[')) current = l;
            else if (current == $"[{section}]" && l.Split('=') is [var k, var v] && k.Trim() == key) return v.Trim();
        }
        return null;
    }

    [Fact]
    public void Apply_ReplacesTheView()
    {
        var ini = Apply("[Player]\r\nScreenPlayerY = 12.0\r\n[TableOverride]\r\nViewCabMode = 0\r\nViewCabVOfs = -200.0\r\n");
        Assert.Equal("-17.946764", Value(ini, "Player", "ScreenPlayerY"));
        Assert.Equal("2", Value(ini, "TableOverride", "ViewCabMode"));
        Assert.Equal("-6.866386", Value(ini, "TableOverride", "ViewCabVOfs"));
    }

    [Fact]
    public void Apply_AddsWhatIsMissing_EvenSections()
    {
        var ini = Apply("[TableOption]\r\nLUT = 1\r\n");
        Assert.Equal("49.880154", Value(ini, "Player", "ScreenPlayerZ"));
        Assert.Equal("2", Value(ini, "TableOverride", "ViewCabMode"));
        Assert.Equal("1", Value(ini, "TableOption", "LUT"));
    }

    // The reference relies on the cabinet's own screen size there: the table must as well.
    [Theory]
    [InlineData("[Player]\r\nScreenWidth = 0.0\r\n", "Player", "ScreenWidth")]
    [InlineData("[Player]\r\nScreenPlayerX = 0.03\r\n", "Player", "ScreenPlayerX")]
    [InlineData("[TableOverride]\r\nViewCabFOV = 65.9\r\n", "TableOverride", "ViewCabFOV")]
    public void Apply_RemovesWhatTheReferenceLeavesOut(string ini, string section, string key) =>
        Assert.Null(Value(Apply(ini), section, key));

    [Fact]
    public void Apply_KeepsEverythingElse()
    {
        var ini = Apply("[Player]\r\nEmissionScale = 0.3\r\nMusicVolume = 70\r\n[TableOverride]\r\nToneMapper = 4\r\nViewDTMode = 1\r\n[TableOption]\r\nA b = 1\r\n");
        Assert.Equal("0.3", Value(ini, "Player", "EmissionScale"));
        Assert.Equal("70", Value(ini, "Player", "MusicVolume"));
        Assert.Equal("4", Value(ini, "TableOverride", "ToneMapper"));
        Assert.Equal("1", Value(ini, "TableOverride", "ViewDTMode"));
        Assert.Equal("1", Value(ini, "TableOption", "A b"));
    }

    [Fact]
    public void Apply_SameSize_KeepsTheScales()
    {
        var ini = Apply("");
        Assert.Equal("1.200000", Value(ini, "TableOverride", "ViewCabScaleX"));
        Assert.Equal("1.100000", Value(ini, "TableOverride", "ViewCabScaleY"));
    }

    // A smaller table is stretched more, so it fills the screen as the reference does.
    [Fact]
    public void Apply_OtherSize_AdjustsTheScales()
    {
        var ini = Apply("", new PlayfieldSize(952, 2115));
        Assert.Equal("1.290756", Value(ini, "TableOverride", "ViewCabScaleX")); // 1.2 x 1024 / 952
        Assert.Equal("1.222222", Value(ini, "TableOverride", "ViewCabScaleY")); // 1.1 x 2350 / 2115
        Assert.Equal("0.970536", Value(ini, "TableOverride", "ViewCabScaleZ"));
    }

    // VPX limits the scales to 0.5 - 1.5.
    [Fact]
    public void Apply_ScalesStayInVpxsRange() =>
        Assert.Equal("1.500000", Value(Apply("", new PlayfieldSize(500, 2350)), "TableOverride", "ViewCabScaleX"));

    [Fact]
    public void Apply_Twice_ChangesNothingMore()
    {
        var once = Apply("[Player]\r\nMusicVolume = 70\r\n");
        Assert.Equal(once, Apply(once));
    }

    [Fact]
    public void ReadSize_FromGameData()
    {
        byte[] Float(string tag, float v) => [.. BitConverter.GetBytes(8), .. Encoding.ASCII.GetBytes(tag), .. BitConverter.GetBytes(v)];
        byte[] data = [.. Float("LEFT", 0), .. Float("TOPX", 10), .. Float("RGHT", 952), .. Float("BOTM", 2172), .. BitConverter.GetBytes(4), .. "ENDB"u8];
        Assert.Equal(new PlayfieldSize(952, 2162), VpxGameData.ReadSize(data));
    }

    [Fact]
    public void ReadSize_Missing_IsNull() => Assert.Null(VpxGameData.ReadSize([.. BitConverter.GetBytes(4), .. "ENDB"u8]));
}
