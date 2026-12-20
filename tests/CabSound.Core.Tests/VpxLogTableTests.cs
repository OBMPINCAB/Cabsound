using CabSound.Core;
using Xunit;

namespace CabSound.Core.Tests;

/// <summary>VPX 10.9's own menu starts tables inside one process: only its log says which one is playing.</summary>
public class VpxLogTableTests
{
    private const string Start = "2026-12-01 10:59:46.556 INFO  [Main] [VPApp::InitInstance@354] Starting VPX - v10.9.0 Beta";
    private const string Ready = "2026-12-01 10:59:48.175 INFO  [Main] [Player::Player@464] Startup done";
    private const string ClosingPlayer = "2026-12-01 10:59:51.114 INFO  [Main] [Player::~Player@1579] Closing player...";
    private const string ClosingVpx = "2026-12-01 11:12:04.529 INFO  [Main] [WinMain@268] Closing VPX...";

    private static string Load(string name) =>
        $@"2026-12-01 10:59:50.828 INFO  [3228] [PinTable::LoadGameFromFilename@1479] LoadGameFromFilename C:\VPinball 10.9\Tables\{name}\{name}.vpx";

    private static string? After(params string[] lines)
    {
        var log = new VpxLogTable();
        foreach (var l in lines) log.Read(l);
        return log.Current;
    }

    [Fact]
    public void InTheMenu_NoTable() => Assert.Null(After(Start, Ready));

    [Fact]
    public void TableStartedFromTheMenu() =>
        Assert.Equal("Monster Bash", After(Start, Ready, Load("Monster Bash"), ClosingPlayer, Ready));

    // Until then the menu is still on the screen.
    [Fact]
    public void WhileLoading_NoTableYet() =>
        Assert.Null(After(Start, Ready, Load("Monster Bash"), ClosingPlayer));

    // 10.9 rev 7267 keeps the menu's player and swaps the table into it: no "Startup done" until back in the menu.
    private const string SwappedIn =
        "2026-12-09 21:32:11.024 INFO  [Main] [Player::CanSwitchTableInPlace@703] Table switch converted to in-place transition";

    [Fact]
    public void TableSwappedIntoTheMenusPlayer() =>
        Assert.Equal("Monster Bash", After(Start, Ready, Load("Monster Bash"), SwappedIn));

    [Fact]
    public void SwappedInTableLeft_NoTable() =>
        Assert.Null(After(Start, Ready, Load("A"), SwappedIn, ClosingPlayer, Ready));

    [Fact]
    public void BackInTheMenu_NoTable() =>
        Assert.Null(After(Start, Ready, Load("A"), ClosingPlayer, Ready, ClosingPlayer, Ready));

    [Fact]
    public void SecondTable() =>
        Assert.Equal("B", After(Start, Ready, Load("A"), ClosingPlayer, Ready, ClosingPlayer, Ready, Load("B"), ClosingPlayer, Ready));

    [Fact]
    public void VpxClosed_NoTable() =>
        Assert.Null(After(Start, Load("A"), Ready, ClosingPlayer, ClosingVpx));

    [Fact]
    public void AfterACrash_ANewStartForgetsTheTable() =>
        Assert.Null(After(Start, Load("A"), Ready, Start));

    [Fact]
    public void NamesWithDotsAndCommas() =>
        Assert.Equal("Avengers (Stern 2012)4k1.4.1", After(Start, Load("Avengers (Stern 2012)4k1.4.1"), Ready));

    [Fact]
    public void LinesWithCarriageReturn() =>
        Assert.Equal("A", After(Start, Load("A") + "\r", Ready + "\r"));
}
