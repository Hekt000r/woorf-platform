using Woorf.Engine.Events;

namespace Woorf.Engine.DataModel;

public abstract partial class BasePart
{
    private bool canTouch = true;
    private readonly HashSet<BasePart> touchingParts = [];
    /// <summary>Reports a newly touching part.</summary>
    public ScriptSignal Touched { get; }
    /// <summary>Reports the end of contact with another part.</summary>
    public ScriptSignal TouchEnded { get; }
    /// <summary>Disabling touch disconnects both touch signals and prevents new subscriptions.</summary>
    public bool CanTouch
    {
        get => canTouch;
        set
        {
            if (canTouch == value) return;
            canTouch = value;
            if (!value) { Touched.DisconnectAll(); TouchEnded.DisconnectAll(); }
            FirePropertyChanged("CanTouch");
        }
    }

    /// <summary>Returns parts currently tracked as touching this part.</summary>
    /// <returns>Live collidable contacts, empty for a noncollidable part without touch listeners.</returns>
    public IReadOnlyList<BasePart> GetTouchingParts() => !CanCollide && !Touched.HasConnections ? []
        : touchingParts.Where(part => !part.IsDestroyed && part.Parent is not null && part.CanCollide).ToArray();

    internal void SetTouchingParts(IEnumerable<BasePart> parts)
    {
        touchingParts.Clear();
        touchingParts.UnionWith(parts);
    }
}
