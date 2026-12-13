using System.Globalization;

namespace Woorf.Engine.Datatypes;

/// <summary>Three single-precision components in engine coordinate order.</summary>
/// <param name="x">X component.</param>
/// <param name="y">Y component.</param>
/// <param name="z">Z component.</param>
public readonly struct Vector3(float x, float y, float z) : IEquatable<Vector3>
{
    /// <summary>Component along the X axis.</summary>
    public float X { get; } = x;
    /// <summary>Component along the Y axis.</summary>
    public float Y { get; } = y;
    /// <summary>Component along the Z axis.</summary>
    public float Z { get; } = z;
    /// <summary>Euclidean length.</summary>
    public float Magnitude => MathF.Sqrt(X * X + Y * Y + Z * Z);
    /// <summary>Normalized direction. A zero vector yields nonfinite components.</summary>
    public Vector3 Unit => this / Magnitude;

    /// <summary>Adds corresponding components.</summary>
    /// <param name="left">Left operand.</param>
    /// <param name="right">Right operand.</param>
    /// <returns>Resulting vector.</returns>
    public static Vector3 operator +(Vector3 left, Vector3 right) => new(left.X + right.X, left.Y + right.Y, left.Z + right.Z);
    /// <summary>Subtracts corresponding components.</summary>
    /// <param name="left">Left operand.</param>
    /// <param name="right">Right operand.</param>
    /// <returns>Resulting vector.</returns>
    public static Vector3 operator -(Vector3 left, Vector3 right) => new(left.X - right.X, left.Y - right.Y, left.Z - right.Z);
    /// <summary>Scales all components uniformly.</summary>
    /// <param name="value">Left operand.</param>
    /// <param name="scalar">Right operand.</param>
    /// <returns>Resulting vector.</returns>
    public static Vector3 operator *(Vector3 value, float scalar) => new(value.X * scalar, value.Y * scalar, value.Z * scalar);
    /// <summary>Divides all components by a scalar.</summary>
    /// <param name="value">Left operand.</param>
    /// <param name="scalar">Right operand.</param>
    /// <returns>Resulting vector.</returns>
    public static Vector3 operator /(Vector3 value, float scalar) => new(value.X / scalar, value.Y / scalar, value.Z / scalar);
    /// <summary>Computes the scalar product.</summary>
    /// <param name="other">Second direction.</param>
    /// <returns>Sum of component products.</returns>
    public float Dot(Vector3 other) => X * other.X + Y * other.Y + Z * other.Z;
    /// <summary>Computes the right-handed vector product.</summary>
    /// <param name="other">Second operand.</param>
    /// <returns>A perpendicular vector with magnitude equal to the spanned area.</returns>
    public Vector3 Cross(Vector3 other) => new(Y * other.Z - Z * other.Y, Z * other.X - X * other.Z, X * other.Y - Y * other.X);
    /// <summary>Interpolates toward the goal without clamping the interpolation factor.</summary>
    /// <param name="goal">Target vector.</param>
    /// <param name="alpha">Interpolation factor, with zero at the start and one at the goal.</param>
    /// <returns>The interpolated or extrapolated vector.</returns>
    public Vector3 Lerp(Vector3 goal, float alpha) => this + (goal - this) * alpha;

    /// <summary>Compares components exactly without a tolerance.</summary>
    /// <param name="other">Value to compare.</param>
    /// <returns>True for equal values.</returns>
    public bool Equals(Vector3 other) => X == other.X && Y == other.Y && Z == other.Z;
    /// <inheritdoc/>
    public override bool Equals(object? other) => other is Vector3 vector && Equals(vector);
    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(X, Y, Z);
    /// <summary>Tests exact component equality.</summary>
    /// <param name="left">Left operand.</param>
    /// <param name="right">Right operand.</param>
    /// <returns>True when the comparison holds.</returns>
    public static bool operator ==(Vector3 left, Vector3 right) => left.Equals(right);
    /// <summary>Tests for a difference in any component.</summary>
    /// <param name="left">Left operand.</param>
    /// <param name="right">Right operand.</param>
    /// <returns>True when the comparison holds.</returns>
    public static bool operator !=(Vector3 left, Vector3 right) => !left.Equals(right);
    /// <summary>Formats comma-separated components using invariant culture.</summary>
    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"{X}, {Y}, {Z}");
}
