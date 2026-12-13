using Woorf.Engine.Projects;
using Woorf.Engine.Scripting;
using Woorf.Engine.Scheduling;
using Woorf.Engine.Networking;
using GameDataModel = Woorf.Engine.DataModel.DataModel;

namespace Woorf.Engine;

/// <summary>Runs headless Luau workloads through scheduler completion and shutdown.</summary>
/// <remarks>Use <see cref="LocalPlayHost"/> for interactive, frame-driven play.</remarks>
public static class LuauRuntime
{
    /// <summary>Starts an authoritative server and isolated local client sessions.</summary>
    /// <param name="project">The loaded server graph and script sources.</param>
    /// <param name="clients">Number of simulated clients, from 1 through 32.</param>
    /// <returns>Zero on success or one if execution or shutdown fails.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The client count is outside the supported range.</exception>
    public static int ExecuteProject(LoadedProject project, int clients)
    {
        if (clients is < 1 or > 32) throw new ArgumentOutOfRangeException(nameof(clients));
        var host = new LocalNetworkHost(project, clients, new MonotonicClock());
        int status;
        using (host) status = host.Run();
        // Shutdown callbacks can fail during disposal.
        return status != 0 || host.HasFailed ? 1 : 0;
    }

    /// <summary>Runs a standalone script against a fresh game using elapsed wall time.</summary>
    /// <param name="source">Luau source text.</param>
    /// <param name="filePath">Diagnostic chunk name. The caller supplies the file contents.</param>
    /// <returns>Zero on success or one on script failure.</returns>
    public static int Execute(string source, string filePath) => Execute(source, filePath, new MonotonicClock());

    /// <summary>Runs a standalone script with caller-controlled scheduling.</summary>
    /// <param name="source">Luau source text.</param>
    /// <param name="filePath">Diagnostic chunk name.</param>
    /// <param name="clock">Time source used for scheduling and shutdown deadlines.</param>
    /// <returns>Zero on success or one on script failure.</returns>
    public static int Execute(string source, string filePath, IRuntimeClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        using var session = new LuauSession(new GameDataModel(), clock);
        return session.RunToCompletion(session.Execute(source, filePath));
    }

    /// <summary>Runs server scripts on the supplied project graph with a monotonic clock.</summary>
    /// <param name="project">The mutable game and scripts returned by <see cref="ProjectLoader.Load"/>.</param>
    /// <returns>Zero on success or one on script failure.</returns>
    public static int ExecuteProject(LoadedProject project) => ExecuteProject(project, new MonotonicClock());

    /// <summary>Runs server scripts on the supplied graph with caller-controlled scheduling.</summary>
    /// <param name="project">The game graph is mutated in place. Reload it for an independent run.</param>
    /// <param name="clock">Time source used for scheduling and shutdown deadlines.</param>
    /// <returns>Zero on success or one on script failure.</returns>
    public static int ExecuteProject(LoadedProject project, IRuntimeClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        using var session = new LuauSession(project.Game, clock);
        return session.RunToCompletion(session.StartScripts(project.Scripts));
    }
}
