using CabSound.Core;
using NAudio.CoreAudioApi;

namespace CabSound.Platform;

/// <summary>
/// The cabinet's USB sound card, found by endpoint ID (stable) or, if Windows gave it a new ID
/// (e.g. after a USB port change), by name. Choice rules: SoundCardChoice.
/// </summary>
public static class AudioDevice
{
    public static MMDevice? Find(string? id, string nameHint)
    {
        var active = new MMDeviceEnumerator().EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active).ToList();
        var picked = SoundCardChoice.Pick(active.Select(d => (d.ID, d.FriendlyName)).ToList(), id, nameHint);
        return active.FirstOrDefault(d => d.ID == picked);
    }

    public static void SetVolume(MMDevice device, int percent) =>
        device.AudioEndpointVolume.MasterVolumeLevelScalar = Math.Clamp(percent, 0, 100) / 100f;
}
