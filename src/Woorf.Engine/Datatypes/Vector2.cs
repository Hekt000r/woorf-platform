namespace Woorf.Engine.Datatypes;

/// <summary>Two single-precision components used for screen and layout coordinates.</summary>
/// <param name="X">Horizontal component.</param>
/// <param name="Y">Vertical component.</param>
public readonly record struct Vector2(float X, float Y)
{
    /// <summary>Euclidean length.</summary>
    public float Magnitude => MathF.Sqrt(X * X + Y * Y);
    /// <summary>Normalized direction. A zero vector yields nonfinite components.</summary>
    public Vector2 Unit => this / Magnitude;
    /// <summary>Adds corresponding components.</summary>
    /// <param name="a">Left operand.</param>
    /// <param name="b">Right operand.</param>
    /// <returns>Resulting vector.</returns>
    public static Vector2 operator +(Vector2 a, Vector2 b) => new(a.X + b.X, a.Y + b.Y);
    /// <summary>Subtracts corresponding components.</summary>
    /// <param name="a">Left operand.</param>
    /// <param name="b">Right operand.</param>
    /// <returns>Resulting vector.</returns>
    public static Vector2 operator -(Vector2 a, Vector2 b) => new(a.X - b.X, a.Y - b.Y);
    /// <summary>Scales both components by the same factor.</summary>
    /// <param name="a">Left operand.</param>
    /// <param name="b">Right operand.</param>
    /// <returns>Resulting vector.</returns>
    public static Vector2 operator *(Vector2 a, float b) => new(a.X * b, a.Y * b);
    /// <summary>Divides both components by a scalar.</summary>
    /// <param name="a">Left operand.</param>
    /// <param name="b">Right operand.</param>
    /// <returns>Resulting vector.</returns>
    public static Vector2 operator /(Vector2 a, float b) => new(a.X / b, a.Y / b);
    /// <summary>Computes the scalar product with another vector.</summary>
    /// <param name="other">Second direction.</param>
    /// <returns>Sum of component products.</returns>
    public float Dot(Vector2 other) => X * other.X + Y * other.Y;
}
