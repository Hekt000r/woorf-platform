using System.Runtime.InteropServices;

namespace Woorf.Engine.Audio;

internal sealed class WindowsWave : IDisposable
{
    private static readonly uint HeaderSize = (uint)Marshal.SizeOf<WaveHeader>();
    private nint device, header;
    private GCHandle samples;
    private bool isPrepared;

    internal static WindowsWave? Start(WaveClip clip, double position, double speed, double volume)
    {
        var audio = new WindowsWave();
        if (audio.Queue(clip, position, speed, volume)) return audio;
        audio.Dispose();
        return null;
    }

    private bool Queue(WaveClip clip, double position, double speed, double volume)
    {
        var rate = (uint)Math.Max(1, Math.Round(clip.SampleRate * speed));
        var format = new WaveFormat
        {
            Format = 1, Channels = clip.Channels, SampleRate = rate, Bits = clip.BitsPerSample,
            BlockAlign = (ushort)clip.FrameSize, BytesPerSecond = rate * (uint)clip.FrameSize,
        };
        var bytes = clip.GetOutputSamples(position, volume);
        if (bytes.Length == 0 || waveOutOpen(out device, uint.MaxValue, ref format, 0, 0, 0) != 0)
        {
            device = 0;
            return false;
        }
        samples = GCHandle.Alloc(bytes, GCHandleType.Pinned);
        header = Marshal.AllocHGlobal((int)HeaderSize);
        Marshal.StructureToPtr(new WaveHeader
        {
            Data = samples.AddrOfPinnedObject(), BufferLength = (uint)bytes.Length,
        }, header, false);
        isPrepared = waveOutPrepareHeader(device, header, HeaderSize) == 0;
        return isPrepared && waveOutWrite(device, header, HeaderSize) == 0;
    }

    public void Dispose()
    {
        if (device == 0) return;
        if (isPrepared)
        {
            waveOutReset(device);
            if (waveOutUnprepareHeader(device, header, HeaderSize) != 0) return;
        }
        waveOutClose(device);
        device = 0;
        Marshal.FreeHGlobal(header);
        if (samples.IsAllocated) samples.Free();
    }

    [StructLayout(LayoutKind.Sequential, Pack = 2)]
    private struct WaveFormat
    {
        internal ushort Format, Channels;
        internal uint SampleRate, BytesPerSecond;
        internal ushort BlockAlign, Bits, ExtraSize;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WaveHeader
    {
        internal nint Data;
        internal uint BufferLength, BytesRecorded;
        internal nuint User;
        internal uint Flags, Loops;
        internal nint Next;
        internal nuint Reserved;
    }

    [DllImport("winmm.dll", ExactSpelling = true)]
    private static extern uint waveOutOpen(out nint device, uint id, ref WaveFormat format, nint callback, nint instance, uint flags);
    [DllImport("winmm.dll", ExactSpelling = true)]
    private static extern uint waveOutPrepareHeader(nint device, nint header, uint size);
    [DllImport("winmm.dll", ExactSpelling = true)]
    private static extern uint waveOutWrite(nint device, nint header, uint size);
    [DllImport("winmm.dll", ExactSpelling = true)]
    private static extern uint waveOutReset(nint device);
    [DllImport("winmm.dll", ExactSpelling = true)]
    private static extern uint waveOutUnprepareHeader(nint device, nint header, uint size);
    [DllImport("winmm.dll", ExactSpelling = true)]
    private static extern uint waveOutClose(nint device);
}
