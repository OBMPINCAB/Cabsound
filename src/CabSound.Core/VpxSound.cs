using System.Text;

namespace CabSound.Core;

/// <summary>Where VPX plays a sound: Table = positioned on the playfield (exciters), Backglass = plain stereo (backbox).</summary>
public enum SoundOutput { Table = 0, Backglass = 1 }

/// <summary>
/// One GameStg/SoundN stream of a .vpx (file version 10.8): name, path, a dummy string, WAVEFORMATEX (18 bytes, .wav
/// only), int length + data, then 17 bytes (byte output, int volume, pan, fade, volume). Sound streams are not part of
/// the table hash, so changing one keeps the table valid.
/// </summary>
public sealed class VpxSound
{
    private const int TailLength = 17;
    private readonly byte[] _dummy, _format, _tail;

    public string Name { get; }
    public string Path { get; }
    public byte[] Data { get; }
    public bool IsWav => _format.Length == 18;
    public int Channels => IsWav ? BitConverter.ToUInt16(_format, 2) : 0;
    public int Rate => IsWav ? BitConverter.ToInt32(_format, 4) : 0;
    public int Bits => IsWav ? BitConverter.ToUInt16(_format, 14) : 0;
    public SoundOutput Output => _tail[0] == 1 ? SoundOutput.Backglass : SoundOutput.Table;
    public SoundInfo Info => new(Name, Output, Channels, Bits, IsWav, SoundAudio.Facts(this));

    /// <summary>Stereo 16-bit PCM table sounds: VPX's SSF mode positions mono sounds best.</summary>
    public bool CanMakeMono => IsWav && Channels == 2 && Bits == 16 && Output == SoundOutput.Table;

    private VpxSound(string name, string path, byte[] dummy, byte[] format, byte[] data, byte[] tail)
    {
        Name = name; Path = path; _dummy = dummy; _format = format; Data = data; _tail = tail;
    }

    public static VpxSound Parse(byte[] stream)
    {
        try
        {
            var p = 0;
            byte[] Bytes(int n) { var b = stream[p..(p + n)]; p += n; return b; }
            byte[] Sized() { var n = BitConverter.ToInt32(stream, p); p += 4; return Bytes(n); }
            var name = Encoding.Latin1.GetString(Sized());
            var path = Encoding.Latin1.GetString(Sized());
            var dummy = Sized();
            var format = path.EndsWith(".wav", StringComparison.OrdinalIgnoreCase) ? Bytes(18) : [];
            var data = Sized();
            if (stream.Length - p != TailLength) throw new InvalidDataException($"Sound '{name}': {stream.Length - p} bytes after the data, expected {TailLength}");
            return new VpxSound(name, path, dummy, format, data, Bytes(TailLength));
        }
        catch (ArgumentException e) { throw new InvalidDataException("Sound stream too short", e); }
    }

    public byte[] Write()
    {
        var ms = new MemoryStream();
        var w = new BinaryWriter(ms);
        void Sized(byte[] b) { w.Write(b.Length); w.Write(b); }
        Sized(Encoding.Latin1.GetBytes(Name));
        Sized(Encoding.Latin1.GetBytes(Path));
        Sized(_dummy);
        w.Write(_format);
        Sized(Data);
        w.Write(_tail);
        return ms.ToArray();
    }

    /// <summary>Same sound with another output: Backglass = plain stereo on the backbox (for callouts and game effects).</summary>
    public VpxSound WithOutput(SoundOutput output)
    {
        var tail = (byte[])_tail.Clone();
        tail[0] = (byte)output;
        return new VpxSound(Name, Path, _dummy, _format, Data, tail);
    }

    /// <summary>This sound with the audio (format + data) of an older copy of it, e.g. stereo from a backup;
    /// output and volume/pan/fade settings stay as they are now.</summary>
    public VpxSound WithAudioFrom(VpxSound older)
    {
        if (!older.Name.Equals(Name, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException($"{older.Name} is not {Name}", nameof(older));
        return new VpxSound(Name, Path, older._dummy, older._format, older.Data, _tail);
    }

    /// <summary>Case-insensitive; a pattern ending in * matches names starting with the rest.</summary>
    public static bool NameMatches(string name, IEnumerable<string> patterns) => patterns.Any(p =>
        p.EndsWith('*') ? name.StartsWith(p[..^1], StringComparison.OrdinalIgnoreCase) : name.Equals(p, StringComparison.OrdinalIgnoreCase));

    /// <summary>(L+R)/2 per sample; name, path and the sound's volume/pan/fade settings stay. Peaks are absolute sample values.</summary>
    public (VpxSound Mono, int PeakIn, int PeakOut) MakeMono()
    {
        if (!CanMakeMono) throw new InvalidOperationException($"Sound '{Name}' is not a stereo 16-bit table sound");
        var frames = Data.Length / 4;
        var mono = new byte[frames * 2];
        int peakIn = 0, peakOut = 0;
        for (var i = 0; i < frames; i++)
        {
            int l = BitConverter.ToInt16(Data, i * 4), r = BitConverter.ToInt16(Data, i * 4 + 2);
            var m = (l + r) / 2;
            peakIn = Math.Max(peakIn, Math.Max(Math.Abs(l), Math.Abs(r)));
            peakOut = Math.Max(peakOut, Math.Abs(m));
            BitConverter.TryWriteBytes(mono.AsSpan(i * 2), (short)m);
        }
        var format = (byte[])_format.Clone();
        BitConverter.TryWriteBytes(format.AsSpan(2), (ushort)1);
        BitConverter.TryWriteBytes(format.AsSpan(8), Rate * 2);
        BitConverter.TryWriteBytes(format.AsSpan(12), (ushort)2);
        return (new VpxSound(Name, Path, _dummy, format, mono, _tail), peakIn, peakOut);
    }
}
