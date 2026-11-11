using CabSound.Core;
using Xunit;

namespace CabSound.Core.Tests;

public sealed class SwitchOverTests : IDisposable
{
    private const string RealConfig =
        "# Headroom for boosts - applies to all channels\r\nChannel: all\r\nPreamp: -5 dB\r\n\r\n" +
        "Channel: SUB\r\nFilter: ON LP Fc 90 Hz\r\n\r\nChannel: all\r\n\r\nInclude: PinVolSSF.txt\r\nDevice: all\r\n";

    private readonly string _dir = Directory.CreateTempSubdirectory("cabsound-test-").FullName;
    private string Config => Path.Combine(_dir, "config.txt");
    private string Backups => Path.Combine(_dir, "backups");
    private static readonly DateTime Now = new(2026, 11, 10, 6, 1, 16);

    public SwitchOverTests() => File.WriteAllText(Config, RealConfig);

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    [Fact]
    public void TakeOver_FromPinVol_BacksUpAndSwitches()
    {
        var data = SwitchOver.TakeOver(Config, Backups, Now, CabSoundData.Defaults());

        var text = File.ReadAllText(Config);
        Assert.Contains("Include: CabSoundSSF.txt", text);
        Assert.Contains("# Off while CabSound is active: Preamp: -5 dB", text);
        Assert.Equal(RealConfig, File.ReadAllText(data.SwitchOverBackup!));
    }

    [Fact]
    public void TakeOver_WhenAlreadyCabSound_KeepsFirstBackup()
    {
        var first = SwitchOver.TakeOver(Config, Backups, Now, CabSoundData.Defaults());

        var second = SwitchOver.TakeOver(Config, Backups, Now.AddMinutes(5), first);

        Assert.Equal(first.SwitchOverBackup, second.SwitchOverBackup);
        Assert.Single(Directory.GetFiles(Backups));
        Assert.Equal(RealConfig, File.ReadAllText(second.SwitchOverBackup!));
    }

    [Fact]
    public void RollBack_RestoresOriginalExactly()
    {
        var data = SwitchOver.TakeOver(Config, Backups, Now, CabSoundData.Defaults());

        var after = SwitchOver.RollBack(Config, data);

        Assert.Equal(RealConfig, File.ReadAllText(Config));
        Assert.Null(after.SwitchOverBackup);
    }

    [Fact]
    public void RollBack_WithoutBackup_UsesSwitcher()
    {
        var cabText = EqApoConfigSwitcher.UseCabSound(RealConfig);
        File.WriteAllText(Config, cabText);

        SwitchOver.RollBack(Config, CabSoundData.Defaults());

        Assert.Equal(EqApoConfigSwitcher.UsePinVol(cabText), File.ReadAllText(Config));
    }

    [Fact]
    public void RollBack_KeepsEditsMadeWhileCabSoundWasActive()
    {
        // 2026-11-10: the jack-swap line added after take-over was lost when the old backup was restored
        var data = SwitchOver.TakeOver(Config, Backups, Now, CabSoundData.Defaults());
        File.AppendAllText(Config, "Copy: SL=RL SR=RR RL=SL RR=SR\r\n");

        SwitchOver.RollBack(Config, data);

        Assert.Equal(RealConfig + "Copy: SL=RL SR=RR RL=SL RR=SR\r\n", File.ReadAllText(Config));
    }
}
