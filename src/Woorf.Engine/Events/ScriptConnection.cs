namespace Woorf.Engine.Events;

/// <summary>Removable subscription to a script signal.</summary>
public sealed class ScriptConnection
{
    private ScriptSignal? signal;
    private Action<object?[]>? handler;
    private readonly bool isOnce;

    internal ScriptConnection(ScriptSignal signal, Action<object?[]> handler, bool isOnce)
    {
        this.signal = signal;
        this.handler = handler;
        this.isOnce = isOnce;
        Connected = true;
    }

    /// <summary>Whether the handler is still eligible to run.</summary>
    public bool Connected { get; private set; }
    /// <summary>Raised once after detaching and releasing the handler.</summary>
    public event Action? Disconnected;

    /// <summary>Detaches the handler, ignoring repeated calls.</summary>
    public void Disconnect()
    {
        if (!Connected) return;
        Connected = false;
        signal?.Remove(this);
        signal = null;
        handler = null;
        var onDisconnected = Disconnected;
        Disconnected = null;
        onDisconnected?.Invoke();
    }

    internal void Invoke(object?[] arguments)
    {
        if (!Connected) return;
        var callback = handler!;
        if (isOnce) Disconnect();
        callback(arguments);
    }
}
