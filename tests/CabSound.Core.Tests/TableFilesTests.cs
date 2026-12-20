using CabSound.Core;
using Xunit;

namespace CabSound.Core.Tests;

public sealed class TableFilesTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("cabsound-tables").FullName;
    public void Dispose() => Directory.Delete(_dir, true);

    private void Write(string relative)
    {
        var path = Path.Combine(_dir, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "");
    }

    [Fact]
    public void Find_TablesInTheFolderAndInTheirOwnFolders()
    {
        Write("B.vpx");                // 10.8: all in one folder
        Write("a.fpt");
        Write("notes.txt");
        Write(@"C\C.vpx");             // 10.9: one folder per table
        Write(@"C\C.vbs");
        Write(@"pupBackups\old.vpx");  // not that table's own folder
        Write(@"C\cache\C\C.vpx");

        Assert.Equal(["a.fpt", "B.vpx", @"C\C.vpx"], TableFiles.Find(_dir).Select(f => Path.GetRelativePath(_dir, f)));
    }

    [Fact]
    public void Find_MissingFolder_IsEmpty() => Assert.Empty(TableFiles.Find(Path.Combine(_dir, "none")));
}
