namespace Woorf.Engine.Datatypes;

/// <summary>One layout dimension combining a parent fraction and pixel offset.</summary>
/// <param name="Scale">Fraction of the parent extent.</param>
/// <param name="Offset">Fixed pixel adjustment.</param>
public readonly record struct UDim(float Scale, int Offset)
{
    /// <summary>Converts the dimension to pixels using the supplied parent extent.</summary>
    /// <param name="parentSize">Parent extent in pixels.</param>
    /// <returns>Scaled extent plus the fixed offset.</returns>
    public float Resolve(float parentSize) => Scale * parentSize + Offset;
}

/// <summary>Independent horizontal and vertical layout dimensions.</summary>
/// <param name="X">Horizontal component.</param>
/// <param name="Y">Vertical component.</param>
public readonly record struct UDim2(UDim X, UDim Y)
{
    /// <summary>Combines scale and offset components for both axes.</summary>
    /// <param name="xScale">Fraction of parent width.</param>
    /// <param name="xOffset">Horizontal pixels.</param>
    /// <param name="yScale">Fraction of parent height.</param>
    /// <param name="yOffset">Vertical pixels.</param>
    public UDim2(float xScale, int xOffset, float yScale, int yOffset)
        : this(new(xScale, xOffset), new(yScale, yOffset)) { }
    /// <summary>Creates a fixed pixel size or position.</summary>
    /// <param name="x">Horizontal pixels.</param>
    /// <param name="y">Vertical pixels.</param>
    /// <returns>A dimension with zero scale.</returns>
    public static UDim2 FromOffset(int x, int y) => new(0, x, 0, y);
    /// <summary>Creates a size or position relative to the parent.</summary>
    /// <param name="x">Fraction of parent width.</param>
    /// <param name="y">Fraction of parent height.</param>
    /// <returns>A dimension with zero offsets.</returns>
    public static UDim2 FromScale(float x, float y) => new(x, 0, y, 0);
    /// <summary>Resolves both axes against the parent dimensions in pixels.</summary>
    /// <param name="parentSize">Parent width and height in pixels.</param>
    /// <returns>Resolved pixel coordinates.</returns>
    public Vector2 Resolve(Vector2 parentSize) => new(X.Resolve(parentSize.X), Y.Resolve(parentSize.Y));
}
