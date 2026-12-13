using Woorf.Engine.Events;

namespace Woorf.Engine.DataModel;

/// <summary>One-way event endpoint whose arguments cross isolated game graphs.</summary>
public class RemoteEvent : Instance
{
    internal RemoteEvent(string className = "RemoteEvent") : base(className)
    {
        GetSignal("Destroying").Connect(_ =>
        {
            OnServerEvent.Close();
            OnClientEvent.Close();
        });
    }

    /// <summary>Receives client messages with the sending player supplied by the server.</summary>
    public ScriptSignal OnServerEvent { get; } = new();
    /// <summary>Receives server messages addressed to this client.</summary>
    public ScriptSignal OnClientEvent { get; } = new();
}
