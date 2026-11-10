using NAudio.CoreAudioApi;

namespace CabSound.Platform;

/// <summary>Windows master volume of the default output (your USB Sound Device), 0-100.</summary>
public static class SystemVolume
{
    public static string DeviceName() => Device().FriendlyName;

    public static int Get() => (int)Math.Round(Device().AudioEndpointVolume.MasterVolumeLevelScalar * 100);

    public static void Set(int percent) =>
        Device().AudioEndpointVolume.MasterVolumeLevelScalar = Math.Clamp(percent, 0, 100) / 100f;

    private static MMDevice Device() =>
        new MMDeviceEnumerator().GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
}
