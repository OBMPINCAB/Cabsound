using CabSound.Core;
using Xunit;

namespace CabSound.Core.Tests;

public class MigrationPlannerTests
{
    private static MigrationSource Source() => new()
    {
        TableFiles = ["T.vpx", "T.vbs", "T.ini", "T.directb2s", "T.vbs.bak", "T v2.vpx", "T v2.ini", "extra_glf.ini", "mb_106b_glf.ini"],
        TableFolders = ["T.UltraDMD", "ShowDMD", "cache", "user"],
        Roms = [new("mb_106b.zip", false), new("mb_10.zip", false), new("mbx_1.zip", false), new("eatpm_l4", true), new("mb_106b", true)],
        Nvram = ["mb_106b.nv", "mb_106b.nv.bak", "other.nv"],
        Cfg = ["mb_106b.cfg"],
        AltSound = ["mb_106b"],
        AltColor = ["MB_106B"],
        PupPacks = ["mb_106b", "JAWS", "bumper", "empty"],
        EmptyPupPacks = ["empty"],
        Music = [new("TNA", true), new("song.mp3", false), new("mb_106b", true)],
        UserFiles = ["VPReg.stg", "MbLUT.txt", "SLUT_mb_106b.txt", "other.txt"],
        Aliases = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["mb_me"] = "mb_106b" },
    };

    private static TableMigration Plan(string script) =>
        MigrationPlanner.Plan("T", MigrationScript.Read(script), Source());

    private static List<string> Targets(TableMigration plan, MigrationKind kind) =>
        plan.Items.Where(i => i.Kind == kind).Select(i => i.Target).ToList();

    [Fact]
    public void Plan_TableFiles_OnlyTheTablesOwn() =>
        Assert.Equal(["T.vpx", "T.vbs", "T.ini", "T.directb2s"], Targets(Plan(""), MigrationKind.Table));

    [Fact]
    public void Plan_LooseFileNamedInTheScript_IsCopied() =>
        Assert.Contains("extra_glf.ini", Targets(Plan("f = \"extra_glf.ini\""), MigrationKind.Table));

    [Fact]
    public void Plan_LooseFileNamedAfterTheRom_IsCopied() =>
        Assert.Contains("mb_106b_glf.ini", Targets(Plan("cGameName=\"mb_106b\""), MigrationKind.Table));

    [Fact]
    public void Plan_RomFolderNextToItsZip_IsNotARom() =>
        Assert.DoesNotContain(Plan("cGameName=\"mb_106b\"").Items, i => i.Kind == MigrationKind.Rom && i.IsFolder);

    [Theory]
    [InlineData("PlayMusic x", 1)]
    [InlineData("PlaySound x", 0)]
    public void Plan_MusicFolderNamedAfterTheRom(string line, int count) =>
        Assert.Equal(count, Targets(Plan("cGameName=\"mb_106b\"\n" + line), MigrationKind.Music).Count);

    [Fact]
    public void Plan_EmptyPackNamedInTheScript_IsFlaggedNotCopied()
    {
        var plan = Plan("cPuPPack=\"empty\"");
        Assert.Contains("PuP pack is empty: empty", plan.Flags);
        Assert.Empty(Targets(plan, MigrationKind.Pup));
    }

    // PinUP makes an empty folder for every ROM: no pack, nothing wrong.
    [Fact]
    public void Plan_EmptyFolderOfTheRom_IsNeitherFlaggedNorCopied()
    {
        var plan = Plan("cGameName=\"empty\"");
        Assert.Empty(plan.Flags);
        Assert.Empty(Targets(plan, MigrationKind.Pup));
    }

    [Fact]
    public void Plan_TheFlexDmdObjectIsNotAFolder() =>
        Assert.Empty(Plan("Set f = CreateObject(\"FlexDMD.FlexDMD\")").Flags);

    [Fact]
    public void Plan_MissingDmdFolder_IsFlagged() =>
        Assert.Contains("DMD folder not found: GOTG.UltraDMD", Plan("SetProjectFolder curDir & \"\\GOTG.UltraDMD\"").Flags);

    // A clone needs its parent's zip: same name up to the underscore.
    [Fact]
    public void Plan_RomTable_GetsItsRomFamily() =>
        Assert.Equal([@"pinmame\roms\mb_106b.zip", @"pinmame\roms\mb_10.zip"], Targets(Plan("cGameName=\"mb_106b\""), MigrationKind.Rom));

    [Fact]
    public void Plan_RomInAFolder()
    {
        var item = Assert.Single(Plan("cGameName=\"eatpm_l4\"").Items, i => i.Kind == MigrationKind.Rom);
        Assert.Equal((@"pinmame\roms\eatpm_l4", true), (item.Target, item.IsFolder));
    }

    [Fact]
    public void Plan_NvramAndCfg_ExactRomOnly()
    {
        var plan = Plan("cGameName=\"mb_106b\"");
        Assert.Equal([@"pinmame\nvram\mb_106b.nv"], Targets(plan, MigrationKind.Nvram));
        Assert.Equal([@"pinmame\cfg\mb_106b.cfg"], Targets(plan, MigrationKind.Cfg));
    }

    [Fact]
    public void Plan_SoundColorAndPup_MatchIgnoringCase()
    {
        var plan = Plan("cGameName=\"Mb_106b\"");
        Assert.Equal([@"pinmame\altsound\mb_106b"], Targets(plan, MigrationKind.AltSound));
        Assert.Equal([@"pinmame\altcolor\MB_106B"], Targets(plan, MigrationKind.AltColor));
        Assert.Equal([@"pupvideos\mb_106b"], Targets(plan, MigrationKind.Pup));
    }

    [Fact]
    public void Plan_PackNamedInTheScript() =>
        Assert.Equal([@"pupvideos\JAWS"], Targets(Plan("cPuPPack=\"jaws\""), MigrationKind.Pup));

    [Fact]
    public void Plan_Alias_BringsTheRealRomAndTheAliasFile()
    {
        var plan = Plan("cGameName=\"mb_me\"");
        Assert.Contains(@"pinmame\roms\mb_106b.zip", Targets(plan, MigrationKind.Rom));
        Assert.Equal([@"pinmame\alias.txt"], Targets(plan, MigrationKind.Alias));
    }

    [Fact]
    public void Plan_NoAlias_NoAliasFile() =>
        Assert.Empty(Targets(Plan("cGameName=\"mb_106b\""), MigrationKind.Alias));

    [Theory]
    [InlineData("SetProjectFolder curDir & \"\\T.UltraDMD\"", "T.UltraDMD")]
    [InlineData("FlexDMDPath = \"./ShowDMD/\"", "ShowDMD")]
    [InlineData("TableName = \"T\"\nDirName = curDir & TableName & \".UltraDMD\"", "T.UltraDMD")]
    public void Plan_DmdFolder(string script, string folder) =>
        Assert.Equal([folder], Targets(Plan(script), MigrationKind.Dmd));

    [Fact]
    public void Plan_SystemFoldersAreNeverDmdFolders() =>
        Assert.Empty(Targets(Plan("x = \"cache\" : y = \"user\""), MigrationKind.Dmd));

    [Theory]
    [InlineData("PlayMusic \"TNA\\1.mp3\"", @"music\TNA")]
    [InlineData("song = \"TNA/1.mp3\"", @"music\TNA")]
    [InlineData("MusicSubDirectory = \"TNA\"", @"music\TNA")]
    [InlineData("PlayMusic \"song.mp3\"", @"music\song.mp3")]
    public void Plan_Music(string script, string target) =>
        Assert.Equal([target], Targets(Plan(script), MigrationKind.Music));

    [Fact]
    public void Plan_AWordThatHappensToBeAMusicFolder_IsNotMusic() =>
        Assert.Empty(Targets(Plan("PlaySound \"TNA\""), MigrationKind.Music));

    [Fact]
    public void Plan_UserFiles_ByNameAndByRom()
    {
        var plan = Plan("cGameName=\"mb_106b\"\nf = UserDirectory & \"MbLUT.txt\"");
        Assert.Equal([@"user\MbLUT.txt", @"user\SLUT_mb_106b.txt"], Targets(plan, MigrationKind.User));
    }

    [Fact]
    public void Plan_SavedScores() =>
        Assert.Contains(@"user\VPReg.stg", Targets(Plan("x = LoadValue(\"T\", \"a\")"), MigrationKind.User));

    [Fact]
    public void Plan_MissingRom_IsFlagged() =>
        Assert.Contains("ROM not found: nope_1", Plan("cGameName=\"nope_1\"\nLoadVPM \"1\",\"WPC.VBS\",1").Flags);

    // The family alone does not help: the named ROM itself must be there.
    [Fact]
    public void Plan_OnlyTheFamilyIsThere_IsFlagged() =>
        Assert.Contains("ROM not found: mb_99", Plan("cGameName=\"mb_99\"\nLoadVPM \"1\",\"WPC.VBS\",1").Flags);

    [Fact]
    public void Plan_OriginalTable_NoRomIsNotFlagged() =>
        Assert.Empty(Plan("cGameName=\"nope_1\"").Flags);

    [Fact]
    public void Plan_NeedsRomButNoName_IsFlagged() =>
        Assert.Contains("needs a ROM but no cGameName found", Plan("LoadVPM \"1\",\"WPC.VBS\",1").Flags);

    [Fact]
    public void Plan_SeveralRoms_IsFlagged() =>
        Assert.Contains("several ROM names: mb_106b, eatpm_l4", Plan("cGameName=\"mb_106b\"\ncGameName=\"eatpm_l4\"").Flags);

    [Theory]
    [InlineData("Set d = CreateObject(\"PUPDMDControl.DMD\")", "uses PUPDMDControl.DMD")]
    [InlineData("Set d = CreateObject(\"VPinSPA.Controller\")", "uses VPinSPA.Controller")]
    [InlineData("p = \"C:\\x\\y.csv\"", @"fixed path: C:\x\y.csv")]
    public void Plan_RiskyThings_AreFlagged(string script, string flag) =>
        Assert.Contains(flag, Plan(script).Flags);

    [Fact]
    public void Plan_PackNamedButMissing_IsFlagged() =>
        Assert.Contains("PuP pack not found: GONE", Plan("cPuPPack=\"GONE\"").Flags);

    [Fact]
    public void Plan_NoScript_IsFlagged() =>
        Assert.Contains("script not readable", MigrationPlanner.Plan("T", null, Source()).Flags);

    [Fact]
    public void ParseAliases_ReadsPairs_SkipsCommentsAndJunk()
    {
        var a = MigrationPlanner.ParseAliases("#c,d\r\nafm_113b_me,afm_113b \r\n\r\njunk\r\n");
        Assert.Single(a);
        Assert.Equal("afm_113b", a["AFM_113B_ME"]);
    }

    [Fact]
    public void Unmatched_ListsBackglassesWithoutATable() =>
        Assert.Equal(["Old.directb2s"], MigrationPlanner.Unmatched(["T.vpx", "T.directb2s", "Old.directb2s", "notes.txt"]));
}
