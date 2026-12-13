using Woorf.Engine.Datatypes;

namespace Woorf.Engine.DataModel;

/// <summary>Describes a time-limited trail between two attachment references.</summary>
public sealed class Trail : Instance
{
    private bool isEnabled = true, facesCamera;
    private SequenceValue color = SequenceValue.White;
    private SequenceValue transparency = SequenceValue.Opaque;
    private double lifetime = 2;
    private Attachment? attachment0, attachment1;

    internal Trail() : base("Trail") { }

    /// <summary>Whether the trail should face the viewer.</summary>
    public bool FaceCamera { get => facesCamera; set { if (facesCamera == value) return; facesCamera = value; FirePropertyChanged(nameof(FaceCamera)); } }
    /// <summary>First edge of the trail.</summary>
    public Attachment? Attachment0 { get => attachment0; set { if (attachment0 == value) return; attachment0 = value; FirePropertyChanged(nameof(Attachment0)); } }
    /// <summary>Second edge of the trail.</summary>
    public Attachment? Attachment1 { get => attachment1; set { if (attachment1 == value) return; attachment1 = value; FirePropertyChanged(nameof(Attachment1)); } }

    /// <summary>Whether new trail segments are requested.</summary>
    public bool Enabled { get => isEnabled; set { if (isEnabled == value) return; isEnabled = value; FirePropertyChanged(nameof(Enabled)); } }

    /// <summary>Color sequence over a segment's lifetime.</summary>
    public SequenceValue Color
    {
        get => color;
        set { if (color == value) return; color = value; FirePropertyChanged(nameof(Color)); }
    }

    /// <summary>Transparency sequence over a segment's lifetime.</summary>
    public SequenceValue Transparency
    {
        get => transparency;
        set { if (transparency == value) return; transparency = value; FirePropertyChanged(nameof(Transparency)); }
    }

    /// <summary>Time in seconds for which a segment persists.</summary>
    public double Lifetime
    {
        get => lifetime;
        set
        {
            if (!double.IsFinite(value)) throw new ArgumentException("Expected finite lifetime.");
            var next = Math.Clamp(value, 0, 20);
            if (lifetime == next) return;
            lifetime = next;
            FirePropertyChanged(nameof(Lifetime));
        }
    }

    /// <inheritdoc/>
    protected override bool HasProperty(string property) => property is nameof(Enabled) or nameof(Color)
        or nameof(Transparency) or nameof(Lifetime) or nameof(FaceCamera) or nameof(Attachment0) or nameof(Attachment1)
        || base.HasProperty(property);

    /// <inheritdoc/>
    protected override void CopyPropertiesTo(Instance clone)
    {
        var trail = (Trail)clone;
        trail.isEnabled = isEnabled;
        trail.facesCamera = facesCamera;
        trail.color = color;
        trail.transparency = transparency;
        trail.lifetime = lifetime;
    }

    /// <inheritdoc/>
    protected override void ResolveCloneReferences(Instance clone, IReadOnlyDictionary<Instance, Instance> clones)
    {
        var trail = (Trail)clone;
        trail.attachment0 = Remap(attachment0);
        trail.attachment1 = Remap(attachment1);

        Attachment? Remap(Attachment? attachment) =>
            attachment is not null && clones.TryGetValue(attachment, out var mapped) ? (Attachment)mapped : null;
    }
}
