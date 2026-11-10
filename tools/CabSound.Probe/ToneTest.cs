using System.Runtime.InteropServices;
using CabSound.Core;
using NAudio.CoreAudioApi;
using NAudio.Wave;

/// <summary>
/// Bass routing test: plays a sine on one card output pair of the default device, through
/// Equalizer APO (shared mode). Usage: tone backbox|front|rear [seconds=8] [levelDb=-30] [hz=40]
/// </summary>
static class ToneTest
{
    public static int Run(string[] args)
    {
        // "tone ch <0-7>": one channel only (0 FL, 1 FR, 4 RL, 5 RR, 6 SL, 7 SR)
        int[]? channels = args is ["tone", "ch", var n, ..] && int.TryParse(n, out var c) ? [c] : null;
        if (channels is not null) args = ["tone", $"ch{channels[0]}", .. args[3..]];
        else if (args.Length < 2 || Target(args[1]) is not ToneTarget t)
        {
            Console.WriteLine("Usage: tone backbox|front|rear [seconds=8] [levelDb=-30] [hz=40]   or   tone ch <0-7> [seconds] [levelDb] [hz]");
            return 1;
        }
        else channels = TestTone.ChannelsFor(t);
        var seconds = args.Length > 2 ? double.Parse(args[2]) : 8;
        var levelDb = args.Length > 3 ? double.Parse(args[3]) : -30;
        var hz = args.Length > 4 ? double.Parse(args[4]) : 40;

        var device = new MMDeviceEnumerator().GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
        var format = device.AudioClient.MixFormat;
        var mask = ChannelMask(format);
        Console.WriteLine($"Device: {device.FriendlyName}, {format.Channels} ch, {format.SampleRate} Hz, " +
                          $"{format.Encoding} {format.BitsPerSample} bit, mask 0x{mask:X}");
        if (mask != 0x63F) { Console.WriteLine("Not a 7.1 layout (mask 0x63F expected) - stopping."); return 1; }
        if (format.BitsPerSample != 32) { Console.WriteLine("Mix format isn't 32-bit float - stopping."); return 1; }

        // hz 0 = chime (repeating bell ping, easy to locate)
        var tone = hz == 0
            ? TestTone.Chime(format.SampleRate, format.Channels, channels, levelDb)
            : new TestTone(format.SampleRate, format.Channels, channels, hz, levelDb);
        var target = string.Join("+", channels);
        using var output = new WasapiOut(device, AudioClientShareMode.Shared, true, 100);
        output.Init(new ToneProvider(tone, format));
        Console.WriteLine($"Playing {hz} Hz at {levelDb} dBFS on {target} for {seconds} s...");
        output.Play();
        Thread.Sleep(TimeSpan.FromSeconds(seconds));
        output.Stop();
        Console.WriteLine("Done.");
        return 0;
    }

    static ToneTarget? Target(string s) => s.ToLowerInvariant() switch
    {
        "backbox" => ToneTarget.Backbox,
        "front" => ToneTarget.FrontExciters,
        "rear" => ToneTarget.RearExciters,
        _ => null
    };

    // WAVEFORMATEXTENSIBLE: dwChannelMask sits at byte 20 (after WAVEFORMATEX + wValidBitsPerSample)
    static int ChannelMask(WaveFormat format)
    {
        if (format.Encoding != WaveFormatEncoding.Extensible) return 0;
        var ptr = WaveFormat.MarshalToPtr(format);
        try { return Marshal.ReadInt32(ptr, 20); }
        finally { Marshal.FreeHGlobal(ptr); }
    }

    // Byte-level provider: NAudio's SampleToWaveProvider rejects the device's Extensible float format
    sealed class ToneProvider(TestTone tone, WaveFormat format) : IWaveProvider
    {
        private float[] _samples = [];
        public WaveFormat WaveFormat => format;
        public int Read(byte[] buffer, int offset, int count)
        {
            var n = count / 4;
            if (_samples.Length < n) _samples = new float[n];
            var got = tone.Read(_samples, 0, n);
            Buffer.BlockCopy(_samples, 0, buffer, offset, got * 4);
            return got * 4;
        }
    }
}
