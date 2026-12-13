namespace Woorf.Engine.DataModel;

/// <summary>Primitive solid with a selectable collider shape.</summary>
public class Part : BasePart
{
    internal Part() : base("Part") { }
    /// <summary>Initializes a derived primitive with its catalog class name.</summary>
    /// <param name="className">Class identifier for the derived primitive.</param>
    protected Part(string className) : base(className) { }
    private PartType shape = PartType.Block;
    /// <summary>Geometry used by collision and rendering, limited to blocks and balls.</summary>
    public PartType Shape
    {
        get => shape;
        set
        {
            if (value is not (PartType.Block or PartType.Ball)) throw new ArgumentException("Only Block and Ball shapes are supported.");
            if (shape == value) return;
            shape = value; FirePropertyChanged("Shape");
        }
    }
    /// <inheritdoc/>
    protected override bool HasProperty(string property) => property == "Shape" || base.HasProperty(property);
    /// <inheritdoc/>
    protected override void CopyPropertiesTo(Instance clone) { base.CopyPropertiesTo(clone); ((Part)clone).shape = shape; }
}

/// <summary>Primitive geometry identifiers supported by the runtime.</summary>
public enum PartType
{
    /// <summary>Spherical primitive.</summary>
    Ball = 0,
    /// <summary>Rectangular solid.</summary>
    Block = 1,
}
