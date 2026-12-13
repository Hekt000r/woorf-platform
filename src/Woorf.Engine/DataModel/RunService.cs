namespace Woorf.Engine.DataModel;

/// <summary>Simulation timing signals and endpoint role queries.</summary>
public sealed class RunService : Instance
{
    /// <summary>Publishes elapsed time on a heartbeat tick.</summary>
    public Woorf.Engine.Events.ScriptSignal Heartbeat { get; } = new();
    /// <summary>Reports the simulation step to listeners.</summary>
    public Woorf.Engine.Events.ScriptSignal Stepped { get; } = new();
    internal RunService() : base("RunService") { }

    internal bool IsClientRuntime { get; set; }
    /// <summary>Tests whether scripts run in a client session.</summary>
    /// <returns>True for a client endpoint.</returns>
    public bool IsClient() => IsClientRuntime;
    /// <summary>Tests whether scripts run in a server session.</summary>
    /// <returns>True for a server endpoint.</returns>
    public bool IsServer() => !IsClientRuntime;
}
