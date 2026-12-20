using CabSound.Core;
using Xunit;

namespace CabSound.Core.Tests;

public sealed class MigrationCopyTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("cabsound-mig").FullName;
    private readonly string _root;

    public MigrationCopyTests() => _root = Path.Combine(_dir, "new");
    public void Dispose() => Directory.Delete(_dir, true);

    private string Write(string relative, string text, DateTime? time = null)
    {
        var path = Path.Combine(_dir, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
        if (time is { } t) File.SetLastWriteTimeUtc(path, t);
        return path;
    }

    [Fact]
    public void CopyFile_CopiesContentAndKeepsTheSource()
    {
        var from = Write("a.txt", "hello");
        Assert.Equal(CopyOutcome.Copied, MigrationCopy.CopyFile(from, Path.Combine(_root, @"T\a.txt"), _root));
        Assert.Equal("hello", File.ReadAllText(Path.Combine(_root, @"T\a.txt")));
        Assert.True(File.Exists(from));
    }

    [Fact]
    public void CopyFile_Again_IsSkipped()
    {
        var from = Write("a.txt", "hello");
        var to = Path.Combine(_root, "a.txt");
        MigrationCopy.CopyFile(from, to, _root);
        Assert.Equal(CopyOutcome.Same, MigrationCopy.CopyFile(from, to, _root));
    }

    // e.g. NVRAM already played in 10.9
    [Fact]
    public void CopyFile_NewerTarget_IsKept()
    {
        var from = Write("a.nv", "old", DateTime.UtcNow.AddDays(-1));
        var to = Write(@"new\a.nv", "played");
        Assert.Equal(CopyOutcome.KeptNewer, MigrationCopy.CopyFile(from, to, _root));
        Assert.Equal("played", File.ReadAllText(to));
    }

    [Fact]
    public void CopyFile_OlderTarget_IsReplaced()
    {
        var to = Write(@"new\a.nv", "old", DateTime.UtcNow.AddDays(-1));
        Assert.Equal(CopyOutcome.Copied, MigrationCopy.CopyFile(Write("a.nv", "new score"), to, _root));
        Assert.Equal("new score", File.ReadAllText(to));
    }

    [Fact]
    public void CopyFile_OutsideTheRoot_IsRefused()
    {
        var from = Write("a.txt", "x");
        Assert.Throws<InvalidOperationException>(() => MigrationCopy.CopyFile(from, Path.Combine(_root, @"..\out.txt"), _root));
        Assert.Throws<InvalidOperationException>(() => MigrationCopy.CopyFile(from, _root + @"-other\a.txt", _root));
        Assert.False(File.Exists(Path.Combine(_dir, "out.txt")));
    }

    [Fact]
    public void CopyFile_LeavesNoTempFile()
    {
        MigrationCopy.CopyFile(Write("a.txt", "x"), Path.Combine(_root, "a.txt"), _root);
        Assert.Equal(["a.txt"], Directory.GetFiles(_root).Select(Path.GetFileName));
    }

    [Fact]
    public void Expand_Folder_ListsFilesInSubfolders()
    {
        Write(@"p\1.mp4", "1");
        Write(@"p\s\2.mp4", "2");
        var files = MigrationCopy.Expand(Path.Combine(_dir, "p"), Path.Combine(_root, "q"), true)
            .Select(f => Path.GetRelativePath(_root, f.To)).Order();
        Assert.Equal([@"q\1.mp4", @"q\s\2.mp4"], files);
    }

    // The 10.9 PuP plugin crashes on a PupCapture image whose number does not fit an int (Avengers, 2026-12-01).
    [Theory]
    [InlineData(@"p\PupCapture\12341241234.bmp", true)]
    [InlineData(@"p\pupcapture\a 2147483648.BMP", true)]
    [InlineData(@"p\PupCapture\2147483647.bmp", false)]
    [InlineData(@"p\PupCapture\1228131801234 Cap_33.bmp", false)]
    [InlineData(@"p\PupCapture\12341241234.txt", false)]
    [InlineData(@"p\Other\12341241234.bmp", false)]
    public void CrashesPup(string path, bool expected) =>
        Assert.Equal(expected, MigrationCopy.CrashesPup(path));

    [Fact]
    public void Same_ComparesContent()
    {
        Assert.True(MigrationCopy.Same(Write("a", "abc"), Write("b", "abc")));
        Assert.False(MigrationCopy.Same(Write("c", "abc"), Write("d", "abd")));
        Assert.False(MigrationCopy.Same(Write("e", "abc"), Path.Combine(_dir, "none")));
    }
}
