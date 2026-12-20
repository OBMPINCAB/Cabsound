using CabSound.Core;
using Xunit;

namespace CabSound.Core.Tests;

public class MigrationScriptTests
{
    [Fact]
    public void Read_FindsRomName() =>
        Assert.Equal(["mb_106b"], MigrationScript.Read("Const cGameName = \"mb_106b\"").Roms);

    [Fact]
    public void Read_IgnoresCommentedOutRom() =>
        Assert.Equal(["tz_94ch"], MigrationScript.Read("'cGameName=\"tz_92\"\nx = 1 ' cGameName=\"tz_94h\"\ncGameName = \"tz_94ch\"").Roms);

    [Fact]
    public void Read_ApostropheInsideAStringIsNotAComment() =>
        Assert.Contains("America's Most Haunted.UltraDMD", MigrationScript.Read("SetFolder \"America's Most Haunted.UltraDMD\"").Literals);

    [Fact]
    public void Read_SeveralRoms_KeepsEachOnce() =>
        Assert.Equal(["a_1", "a_2"], MigrationScript.Read("cGameName=\"a_1\"\ncGameName=\"a_2\"\ncGameName=\"A_1\"").Roms);

    [Fact]
    public void Read_StatementsOnOneLine() =>
        Assert.Equal(["x_1"], MigrationScript.Read("Dim cGameName : cGameName = \"x_1\" : Dim y").Roms);

    [Theory]
    [InlineData("Const cPuPPack = \"JAWS\"")]
    [InlineData("Const pGameName = \"JAWS\"")]
    [InlineData("PuPlayer.B2SInit \"\",\"JAWS\"")]
    [InlineData("PuPlayer.Init pBackglass,\"JAWS\"")]
    [InlineData("Controller.B2SName = \"JAWS\"")]
    public void Read_FindsPackNames(string script) =>
        Assert.Equal(["JAWS"], MigrationScript.Read(script).Packs);

    [Fact]
    public void Read_AnOrdinaryStringIsNotAPack() =>
        Assert.Empty(MigrationScript.Read("PlaySound \"bumper\"").Packs);

    [Fact]
    public void Read_MusicLiterals_AreThoseOnLinesAboutMusic()
    {
        var s = MigrationScript.Read("MusicSubDirectory = \"TNA\"\nPlaySound \"KISS\"");
        Assert.Equal(["TNA"], s.MusicLiterals);
    }

    [Theory]
    [InlineData("x = LoadValue(\"TNA\", \"HighScore1\")", true)]
    [InlineData("'x = LoadValue(\"TNA\", \"HighScore1\")", false)]
    public void Read_SavesValues(string script, bool expected) =>
        Assert.Equal(expected, MigrationScript.Read(script).SavesValues);

    [Theory]
    [InlineData("LoadVPM \"01560000\", \"WPC.VBS\", 3.1", true)]
    [InlineData("LoadVPMALT \"01560000\", \"WPC.VBS\", 3.1", true)]
    [InlineData("Sub LoadVPM(a, b, c)", false)]
    [InlineData("Set c = CreateObject(\"B2S.Server\")", false)]
    public void Read_NeedsRom(string script, bool expected) =>
        Assert.Equal(expected, MigrationScript.Read(script).NeedsRom);

    [Theory]
    [InlineData("PlayMusic Song, 1", true)]
    [InlineData("' PlayMusic Song, 1", false)]
    public void Read_PlaysMusic(string script, bool expected) =>
        Assert.Equal(expected, MigrationScript.Read(script).PlaysMusic);

    [Fact]
    public void Read_FindsComObjects() =>
        Assert.Equal(["PUPDMDControl.DMD"], MigrationScript.Read("Set d = CreateObject(\"PUPDMDControl.DMD\")").ComObjects);

    [Fact]
    public void Read_FindsFixedPaths() =>
        Assert.Equal([@"C:\Visual Pinball\x.csv"], MigrationScript.Read("Const p = \"C:\\Visual Pinball\\x.csv\"").FixedPaths);
}
