namespace Woorf.Engine.Scheduling;

/// <summary>Supplies one time base for scheduler deadlines, simulation and shutdown.</summary>
public interface IRuntimeClock
{
    /// <summary>Gets elapsed seconds from a fixed origin. Values must never decrease.</summary>
    double ElapsedSeconds { get; }
    /// <summary>Waits for the next deadline or advances a simulated clock.</summary>
    /// <param name="duration">Time to advance. The scheduler reads <see cref="ElapsedSeconds"/> again after returning.</param>
    void Sleep(TimeSpan duration);
}
