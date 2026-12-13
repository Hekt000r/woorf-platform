using Woorf.Engine.Events;

namespace Woorf.Engine.DataModel;

/// <summary>Dispatches event arguments locally within one runtime.</summary>
public sealed class BindableEvent : Instance
{
    internal BindableEvent() : base("BindableEvent") => GetSignal("Destroying").Connect(_ => Event.Close());
    /// <summary>Signal receiving the arguments passed to Fire.</summary>
    public ScriptSignal Event { get; } = new();
    /// <summary>Synchronously forwards arguments to connected listeners.</summary>
    /// <param name="arguments">Values in listener argument order.</param>
    public void Fire(params object?[] arguments) => Event.Fire(arguments);
}
