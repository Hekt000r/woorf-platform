namespace Woorf.Engine.Events;

/// <summary>Ordered local subscriptions with snapshot dispatch and one-shot support.</summary>
public sealed class ScriptSignal
{
    private readonly List<ScriptConnection> connections = [];
    private bool isClosed;
    private readonly Func<bool>? canConnect;
    internal bool HasConnections => connections.Count > 0;

    /// <summary>Creates an open signal with no subscribers.</summary>
    public ScriptSignal() { }
    internal ScriptSignal(Func<bool> canConnect) => this.canConnect = canConnect;

    /// <summary>Registers a listener and returns its connection, already disconnected if closed.</summary>
    /// <param name="handler">Callback receiving an ordered argument array.</param>
    /// <param name="isOnce">Disconnect before invoking the first callback.</param>
    /// <returns>The subscription handle.</returns>
    /// <exception cref="InvalidOperationException">A touch subscription is attempted while touch is disabled.</exception>
    public ScriptConnection Connect(Action<object?[]> handler, bool isOnce = false)
    {
        ArgumentNullException.ThrowIfNull(handler);
        if (canConnect?.Invoke() == false) throw new InvalidOperationException("Cannot connect touch events when CanTouch is false.");
        var connection = new ScriptConnection(this, handler, isOnce);
        if (isClosed) connection.Disconnect();
        else connections.Add(connection);
        return connection;
    }

    /// <summary>Invokes listeners in registration order, logging callback failures and continuing dispatch.</summary>
    /// <param name="arguments">Payload shared with each handler in this dispatch.</param>
    public void Fire(params object?[] arguments)
    {
        if (isClosed) return;
        foreach (var connection in connections.ToArray())
        {
            try { connection.Invoke(arguments); }
            catch (Exception error) { Console.Error.WriteLine(error.Message); }
        }
    }

    /// <summary>Disconnects all listeners and prevents future delivery.</summary>
    public void Close()
    {
        if (isClosed) return;
        isClosed = true;
        DisconnectAll();
    }

    internal void DisconnectAll()
    {
        foreach (var connection in connections.ToArray()) connection.Disconnect();
    }

    internal void Remove(ScriptConnection connection) => connections.Remove(connection);
}
