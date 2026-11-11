using System;
using CabSound.Core;
using CabSound.Platform;
using NAudio.CoreAudioApi;

namespace CabSound.App;

/// <summary>
/// The engine's real outside world. Runs on the engine thread. Failures are logged and shown as a
/// tray warning, never thrown (the next change simply tries again).
/// </summary>
public sealed class EngineOutput(string? deviceId, string deviceName, Popup popup, Action<string> warn) : IEngineOutput
{
    private MMDevice? _device;

    public void UseSoundCard(string id, string name)
    {
        (deviceId, deviceName, _device) = (id, name, null);
        Log.Write($"Sound card changed to '{name}'");
    }

    public void SetVolume(int percent) => Try("Set volume", () =>
    {
        // Found here (engine thread) and found again after a failure, e.g. card unplugged and back
        _device ??= AudioDevice.Find(deviceId, deviceName) ?? throw new InvalidOperationException($"sound card '{deviceName}' not found");
        try { AudioDevice.SetVolume(_device, percent); }
        catch { _device = null; throw; }
    });

    public void WriteInclude(string text) => Try("Write CabSound.txt", () => SafeFileWriter.Write(Paths.Include, text));

    public void SaveData(CabSoundData data) => Try("Save CabSound.json", () => CabSoundDataFile.Save(Paths.DataFile, data));

    public void ShowPopup(PopupInfo info) => popup.Dispatcher.BeginInvoke(() => popup.ShowInfo(info));

    private void Try(string what, Action action)
    {
        try { action(); }
        catch (Exception e)
        {
            Log.Write($"{what} failed: {e.Message}");
            warn($"{what} failed: {e.Message}");
        }
    }
}
