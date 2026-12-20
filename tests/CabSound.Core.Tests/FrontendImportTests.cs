using System.Text.Json;
using CabSound.Core;
using Xunit;

namespace CabSound.Core.Tests;

/// <summary>Popper media and playlists for VPX 10.9's own launcher.</summary>
public class FrontendImportTests
{
    [Theory]
    [InlineData("PlayField", "T.png", @"medias\(Playfield) T.png")]
    [InlineData("BackGlass", "T.mp4", @"medias\(Backglass) T.mp4")]
    [InlineData("Menu", "T.mp4", @"medias\(FullDMD) T.mp4")] // the third screen
    [InlineData("Wheel", "T.apng", @"medias\(Wheel) T.apng")]
    [InlineData("GameHelp", "T.png", @"medias\(GameHelp) T.png")]
    [InlineData("AudioLaunch", "T.mp3", @"medias\(AudioLaunch) T.mp3")]
    [InlineData("topper", "t.png", @"medias\(Topper) T.png")]
    public void MediaTarget_FollowsTheLaunchersNames(string folder, string file, string expected) =>
        Assert.Equal(expected, FrontendImport.MediaTarget(folder, file, "T"));

    [Theory]
    [InlineData("PlayField", "T2.png")]      // another table
    [InlineData("PlayField", "T (2).png")]
    [InlineData("Loading", "T.mp4")]         // the launcher has its own loading screen
    [InlineData("System", "T.mp4")]
    [InlineData("pthumbs", "T.png")]
    [InlineData("PlayField", "T.txt")]
    public void MediaTarget_NotForThisTable_IsNull(string folder, string file) =>
        Assert.Null(FrontendImport.MediaTarget(folder, file, "T"));

    [Theory]
    [InlineData("Attack from Mars (Bally 1995) LW 2.02", "Attack from Mars", "Bally", 1995)]
    [InlineData("America's Most Haunted (Spooky Pinball 2014) HD LW", "America's Most Haunted", "Spooky Pinball", 2014)]
    [InlineData("Avengers (Stern 2012)4k1.4.1", "Avengers", "Stern", 2012)]
    [InlineData("Nightmare Before Christmas (2024) LW", "Nightmare Before Christmas", "", 2024)]
    [InlineData("The Munsters (PRO)(Original 2020) (MOD)", "The Munsters", "Original", 2020)]
    [InlineData("Guardians of the Galaxy (Mod 1.0.3)", "Guardians of the Galaxy", "", 0)]
    [InlineData("Batman66_1.1.0", "Batman66", "", 0)]
    [InlineData("Mass Effect 1.7", "Mass Effect", "", 0)]
    [InlineData("JAWS_50Th_Anniversary", "JAWS 50Th Anniversary", "", 0)]
    [InlineData("X-Files (Sega 1997) Ejse83 LED Mod (Siggis Mod Table)", "X-Files", "Sega", 1997)]
    [InlineData("Terminator 2 (Williams 1991) LW", "Terminator 2", "Williams", 1991)]
    [InlineData("Rocky Legends", "Rocky Legends", "", 0)]
    public void Describe_ReadsTheTableName(string table, string title, string manufacturer, int year) =>
        Assert.Equal((title, manufacturer, year), FrontendImport.Describe(table));

    [Fact]
    public void InfoJson_HasTitleAndTags()
    {
        using var doc = JsonDocument.Parse(FrontendImport.InfoJson("Attack from Mars (Bally 1995) LW 2.02", ["SCIFI", "GoldStar"]));
        var info = doc.RootElement.GetProperty("Info");
        Assert.Equal("Attack from Mars", info.GetProperty("Title").GetString());
        Assert.Equal("Bally", info.GetProperty("Manufacturer").GetString());
        Assert.Equal(1995, info.GetProperty("Year").GetInt32());
        Assert.Equal(["SCIFI", "GoldStar"], doc.RootElement.GetProperty("User").GetProperty("Tags").EnumerateArray().Select(t => t.GetString()));
    }

    [Fact]
    public void InfoJson_UnknownPartsAreLeftOut()
    {
        using var doc = JsonDocument.Parse(FrontendImport.InfoJson("Mass Effect 1.7", []));
        var info = doc.RootElement.GetProperty("Info");
        Assert.False(info.TryGetProperty("Year", out _));
        Assert.False(info.TryGetProperty("Manufacturer", out _));
    }

    [Fact]
    public void InfoJson_KeepsApostrophesReadable() =>
        Assert.Contains("America's Most Haunted", FrontendImport.InfoJson("America's Most Haunted (Spooky Pinball 2014) HD LW", []));

    // Popper's automatic lists say nothing about a table.
    [Fact]
    public void Tags_LeaveOutAutomaticPlaylists() =>
        Assert.Equal(["SCIFI", "GoldStar"], FrontendImport.Tags(["Home", "All Tables", "Just Added", "SCIFI", "Random", "GoldStar", "Favorites"]));
}
