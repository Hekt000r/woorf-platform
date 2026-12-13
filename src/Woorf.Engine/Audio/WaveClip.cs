using System.Buffers.Binary;

namespace Woorf.Engine.Audio;

internal sealed record WaveClip(byte[] Samples, int SampleRate, ushort Channels, ushort BitsPerSample)
{
    internal int FrameSize => Channels * (BitsPerSample / 8);
    internal double Duration => (double)(Samples.Length / FrameSize) / SampleRate;

    internal static WaveClip? Load(string root, string soundId)
    {
        const string prefix = "rbxasset://";
        if (!soundId.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return null;
        var segments = soundId[prefix.Length..].Replace('\\', '/').Split('/');
        if (segments.Any(segment => segment is "" or "." or ".." ||
            segment.Contains(':') || segment.EndsWith('.') || segment.EndsWith(' ') ||
            segment.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)) return null;
        try
        {
            var path = root;
            foreach (var segment in segments)
            {
                path = Path.Combine(path, segment);
                if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0) return null;
            }
            using var stream = File.OpenRead(path);
            if (stream.Length > 32 * 1024 * 1024) return null;
            using var reader = new BinaryReader(stream);
            return Read(reader);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return null;
        }
    }

    private static WaveClip? Read(BinaryReader reader)
    {
        if (!reader.ReadBytes(4).AsSpan().SequenceEqual("RIFF"u8)) return null;
        reader.ReadUInt32();
        if (!reader.ReadBytes(4).AsSpan().SequenceEqual("WAVE"u8)) return null;
        ushort format = 0, channels = 0, bits = 0;
        var rate = 0;
        byte[]? samples = null;
        var stream = reader.BaseStream;
        while (stream.Length - stream.Position >= 8)
        {
            var kind = reader.ReadBytes(4);
            var size = reader.ReadUInt32();
            var end = stream.Position + size;
            if (end > stream.Length) return null;
            if (kind.AsSpan().SequenceEqual("fmt "u8) && size >= 16)
            {
                format = reader.ReadUInt16();
                channels = reader.ReadUInt16();
                rate = reader.ReadInt32();
                reader.ReadUInt32();
                reader.ReadUInt16();
                bits = reader.ReadUInt16();
            }
            else if (kind.AsSpan().SequenceEqual("data"u8))
                samples = reader.ReadBytes((int)size);
            stream.Position = end + (size & 1);
        }
        if (format != 1 || channels is < 1 or > 2 || rate is < 1 or > 192000 ||
            bits is not (8 or 16) || samples is not { Length: > 0 }) return null;
        var frameSize = channels * (bits / 8);
        return samples.Length % frameSize == 0 ? new WaveClip(samples, rate, channels, bits) : null;
    }

    internal byte[] GetOutputSamples(double position, double volume)
    {
        var offset = Math.Min(Samples.Length / FrameSize, (int)(position * SampleRate)) * FrameSize;
        var output = Samples.AsSpan(offset).ToArray();
        if (volume == 1) return output;
        if (BitsPerSample == 8)
        {
            for (var i = 0; i < output.Length; i++)
                output[i] = (byte)Math.Clamp((output[i] - 128) * volume + 128, 0, 255);
        }
        else
        {
            for (var i = 0; i < output.Length; i += 2)
            {
                var sample = output.AsSpan(i, 2);
                var scaled = BinaryPrimitives.ReadInt16LittleEndian(sample) * volume;
                BinaryPrimitives.WriteInt16LittleEndian(sample, (short)Math.Clamp(scaled, short.MinValue, short.MaxValue));
            }
        }
        return output;
    }
}
