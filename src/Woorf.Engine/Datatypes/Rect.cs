namespace Woorf.Engine.Datatypes;

/// <summary>Rectangle represented by two opposing screen coordinates.</summary>
/// <param name="Min">First corner.</param>
/// <param name="Max">Opposite corner.</param>
public readonly record struct Rect(Vector2 Min, Vector2 Max)
{
    /// <summary>Horizontal span between corners.</summary>
    public float Width => Max.X - Min.X;
    /// <summary>Vertical span between corners.</summary>
    public float Height => Max.Y - Min.Y;
}
