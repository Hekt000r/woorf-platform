using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Woorf.Graphics.Platform;

/// <summary>Windows waitable timer used to pace desktop frames.</summary>
public sealed class FramePacer : IDisposable
{
    private readonly SafeWaitHandle timer;

    /// <summary>Allocates a high-resolution timer on Windows.</summary>
    /// <exception cref="PlatformNotSupportedException">The current platform is not Windows.</exception>
    public FramePacer()
    {
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("The current frame timer backend requires Windows.");
        timer = CreateWaitableTimerExW(0, null, 2, 0x100002);
        if (timer.IsInvalid) { timer.Dispose(); throw new Win32Exception(); }
    }

    /// <summary>Blocks until an absolute Stopwatch timestamp, returning immediately for a past deadline.</summary>
    /// <param name="deadline">Target in Stopwatch ticks.</param>
    public void WaitUntil(long deadline)
    {
        ObjectDisposedException.ThrowIf(timer.IsClosed, this);
        var remaining = Stopwatch.GetElapsedTime(Stopwatch.GetTimestamp(), deadline).Ticks;
        if (remaining <= 0) return;
        var dueTime = -remaining;
        if (!SetWaitableTimer(timer, ref dueTime, 0, 0, 0, false)) throw new Win32Exception();
        if (WaitForSingleObject(timer, uint.MaxValue) != 0) throw new Win32Exception();
    }

    /// <summary>Closes the native timer handle.</summary>
    public void Dispose() => timer.Dispose();

    [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeWaitHandle CreateWaitableTimerExW(nint attributes, string? name, uint flags, uint access);
    [DllImport("kernel32", SetLastError = true)]
    private static extern bool SetWaitableTimer(SafeWaitHandle timer, ref long dueTime, int period, nint callback, nint argument, bool resume);
    [DllImport("kernel32", SetLastError = true)]
    private static extern uint WaitForSingleObject(SafeWaitHandle handle, uint milliseconds);
}
