using Woorf.Engine.Datatypes;

namespace Woorf.Engine.DataModel;

/// <summary>Local coordinate frame for connecting effects to a parent.</summary>
public sealed class Attachment : Instance
{
    private CFrame frame = CFrame.Identity;
    private bool isVisible = false;

    internal Attachment() : base("Attachment") { }

    /// <summary>Transform relative to the parent.</summary>
    public CFrame CFrame
    {
        get => frame;
        set { if (frame == value) return; frame = value; FirePropertyChanged(nameof(CFrame)); }
    }

    /// <summary>Translation component of the local transform.</summary>
    public Vector3 Position
    {
        get => frame.Position;
        set => CFrame = frame.WithPosition(value);
    }

    /// <summary>Whether the attachment marker is requested.</summary>
    public bool Visible
    {
        get => isVisible;
        set { if (isVisible == value) return; isVisible = value; FirePropertyChanged(nameof(Visible)); }
    }

    /// <inheritdoc/>
    protected override bool HasProperty(string property) => property is nameof(CFrame) or nameof(Position) or nameof(Visible) || base.HasProperty(property);

    /// <inheritdoc/>
    protected override void CopyPropertiesTo(Instance clone)
    {
        var attachment = (Attachment)clone;
        attachment.frame = frame;
        attachment.isVisible = isVisible;
    }
}
