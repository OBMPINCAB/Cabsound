using NAudio.CoreAudioApi;

namespace CabSound.Platform;

/// <summary>
/// The cabinet's USB sound card, found by endpoint ID (stable) or, if Windows gave it a new ID
/// (e.g. after a USB port change), by name.
/// </summary>
public static class AudioDevice
{
    public static MMDevice? Find(string? id, string nameHint)
    {
        var active = new MMDeviceEnumerator().EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active).ToList();
        return active.FirstOrDefault(d => id is not null && d.ID == id)
            ?? active.FirstOrDefault(d => d.DeviceFriendlyName.Contains(nameHint, StringComparison.OrdinalIgnoreCase)
                                       || d.FriendlyName.Contains(nameHint, StringComparison.OrdinalIgnoreCase));
    }

    public static void SetVolume(MMDevice device, int percent) =>
        device.AudioEndpointVolume.MasterVolumeLevelScalar = Math.Clamp(percent, 0, 100) / 100f;
}
