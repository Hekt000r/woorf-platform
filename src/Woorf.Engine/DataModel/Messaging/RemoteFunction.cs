namespace Woorf.Engine.DataModel;

/// <summary>Request and response endpoint for yielding calls between isolated sessions.</summary>
public sealed class RemoteFunction : RemoteEvent
{
    internal RemoteFunction() : base("RemoteFunction") { }
}
