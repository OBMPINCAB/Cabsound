using CabSound.Core;
using Xunit;

namespace CabSound.Core.Tests;

public class Vpx109InputTests
{
    private const string Ini = """
        [Player]
        Sound3D = 5
        [Input]
        Mapping.LeftFlipper = Key;225
        Mapping.RightFlipper = Key;229
        Mapping.LeftMagna = Key;224
        Mapping.RightMagna = Key;228
        Mapping.Start = Key;30
        Mapping.Pause = Key;19
        Mapping.ExitGame = Key;41
        Mapping.GenTournament = Key;226 & Key;30
        Mapping.Custom1 =
        Mapping.Plunger0.Position = SDLJoy_03_1;514;P;0.000000;1.000000;1.000000
        """;

    [Fact]
    public void MenuKeys_FromThe109Settings()
    {
        var k = MenuKeys.FromVpx(Vpx109Input.Read(Ini))!;
        Assert.Equal(new MenuKeys(0xA0, 0xA1, 0xA2, 0xA3, 0x31, 0x50), k); // shifts, ctrls, 1, P
    }

    [Fact]
    public void OtherKeys_KeepTheirActionName() =>
        Assert.Contains(new ReservedInput(InputId.Key(0x1B), "VPX", "ExitGame"), Vpx109Input.Read(Ini));

    // A chord reserves none of its keys alone.
    [Fact]
    public void Chords_AreSkipped() =>
        Assert.DoesNotContain(Vpx109Input.Read(Ini), r => r.Name == "GenTournament");

    [Fact]
    public void SeveralKeysForOneAction_AllCount() =>
        Assert.Equal([0xA0, 0x41], Vpx109Input.Read("Mapping.LeftFlipper = Key;225 | Key;4").Select(r => r.Input.Code));

    [Theory]
    [InlineData("[Player]\nLFlipKey = 42")]
    [InlineData("")]
    public void NoMappings_NothingRead(string ini) => Assert.Empty(Vpx109Input.Read(ini));

    [Theory]
    [InlineData("Mapping.X = SDLJoy_03_1;12")]
    [InlineData("Mapping.X = Key;9999")]
    [InlineData("Mapping.X = Key;abc")]
    [InlineData("Mapping.X = Key")]
    public void UnknownInputs_AreSkipped(string ini) => Assert.Empty(Vpx109Input.Read(ini));

    [Theory]
    [InlineData(4, 0x41)]    // A
    [InlineData(29, 0x5A)]   // Z
    [InlineData(30, 0x31)]   // 1
    [InlineData(39, 0x30)]   // 0
    [InlineData(40, 0x0D)]   // Enter
    [InlineData(44, 0x20)]   // Space
    [InlineData(58, 0x70)]   // F1
    [InlineData(69, 0x7B)]   // F12
    [InlineData(80, 0x25)]   // Left
    [InlineData(98, 0x60)]   // numpad 0
    [InlineData(226, 0xA4)]  // left Alt
    public void SdlKeys_ToVirtualKey(int scancode, int vk) => Assert.Equal(vk, SdlKeys.ToVirtualKey(scancode));
}
