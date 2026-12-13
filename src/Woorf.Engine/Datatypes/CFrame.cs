namespace Woorf.Engine.Datatypes;

/// <summary>Position and three basis columns representing a spatial transform.</summary>
/// <param name="position">Origin in parent space.</param>
/// <param name="right">Local positive X axis.</param>
/// <param name="up">Local positive Y axis.</param>
/// <param name="back">Local positive Z axis.</param>
public readonly struct CFrame(Vector3 position, Vector3 right, Vector3 up, Vector3 back) : IEquatable<CFrame>
{
    /// <summary>Origin with the standard Cartesian axes.</summary>
    public static CFrame Identity { get; } = new(default, new(1, 0, 0), new(0, 1, 0), new(0, 0, 1));
    /// <summary>Translation of the frame origin.</summary>
    public Vector3 Position { get; } = position;
    /// <summary>Local positive X axis expressed in the parent frame.</summary>
    public Vector3 RightVector { get; } = right;
    /// <summary>Local positive Y axis expressed in the parent frame.</summary>
    public Vector3 UpVector { get; } = up;
    /// <summary>Local positive Z axis pointing backward.</summary>
    public Vector3 ZVector { get; } = back;
    /// <summary>Forward direction, opposite the Z axis.</summary>
    public Vector3 LookVector => ZVector * -1;
    /// <summary>Basis with the translation removed.</summary>
    public CFrame Rotation => WithPosition(default);

    /// <summary>Creates a translated frame with identity rotation.</summary>
    /// <param name="position">Origin of the new frame.</param>
    public CFrame(Vector3 position) : this(position, new(1, 0, 0), new(0, 1, 0), new(0, 0, 1)) { }

    /// <summary>Replaces translation while retaining all three axes.</summary>
    /// <param name="value">Replacement origin.</param>
    /// <returns>A frame with unchanged orientation.</returns>
    public CFrame WithPosition(Vector3 value) => new(value, RightVector, UpVector, ZVector);
    /// <summary>Applies only the basis to a direction.</summary>
    /// <param name="value">Local direction.</param>
    /// <returns>Direction in parent coordinates.</returns>
    public Vector3 TransformVector(Vector3 value) => RightVector * value.X + UpVector * value.Y + ZVector * value.Z;
    /// <summary>Applies rotation and translation to a point.</summary>
    /// <param name="value">Local point.</param>
    /// <returns>Point in parent coordinates.</returns>
    public Vector3 TransformPoint(Vector3 value) => Position + TransformVector(value);

    /// <summary>Reverses a rigid transform using the transposed rotation.</summary>
    /// <returns>The parent-to-local transform for an orthonormal basis.</returns>
    public CFrame Inverse()
    {
        var rotation = new CFrame(default,
            new(RightVector.X, UpVector.X, ZVector.X),
            new(RightVector.Y, UpVector.Y, ZVector.Y),
            new(RightVector.Z, UpVector.Z, ZVector.Z));
        return rotation.WithPosition(rotation.TransformVector(Position) * -1);
    }

    /// <summary>Rebuilds a perpendicular unit basis while retaining translation.</summary>
    /// <returns>A frame with corrected axes.</returns>
    public CFrame Orthonormalize()
    {
        const float tolerance = 0.000001f;
        var isOrthonormal = MathF.Abs(RightVector.Dot(RightVector) - 1) < tolerance
            && MathF.Abs(UpVector.Dot(UpVector) - 1) < tolerance
            && MathF.Abs(ZVector.Dot(ZVector) - 1) < tolerance
            && MathF.Abs(RightVector.Dot(UpVector)) < tolerance
            && MathF.Abs(RightVector.Dot(ZVector)) < tolerance
            && MathF.Abs(UpVector.Dot(ZVector)) < tolerance
            && RightVector.Cross(UpVector).Dot(ZVector) > 1 - tolerance;
        if (isOrthonormal) return this;
        var right = RightVector.Unit;
        var up = (UpVector - right * right.Dot(UpVector)).Unit;
        return new(Position, right, up, right.Cross(up).Unit);
    }

    /// <summary>Composes transforms by applying the right operand first.</summary>
    /// <param name="left">Outer frame.</param>
    /// <param name="right">Transform relative to the outer frame.</param>
    /// <returns>The composed frame.</returns>
    public static CFrame operator *(CFrame left, CFrame right) => new(left.TransformPoint(right.Position),
        left.TransformVector(right.RightVector), left.TransformVector(right.UpVector), left.TransformVector(right.ZVector));
    /// <summary>Transforms a local point into the parent frame.</summary>
    /// <param name="frame">Local-to-parent transform.</param>
    /// <param name="point">Local point.</param>
    /// <returns>Transformed point.</returns>
    public static Vector3 operator *(CFrame frame, Vector3 point) => frame.TransformPoint(point);
    /// <summary>Translates the origin by a parent-space displacement.</summary>
    /// <param name="frame">Original frame.</param>
    /// <param name="offset">Parent-space displacement.</param>
    /// <returns>Translated frame.</returns>
    public static CFrame operator +(CFrame frame, Vector3 offset) => frame.WithPosition(frame.Position + offset);
    /// <summary>Subtracts a parent-space displacement from the origin.</summary>
    /// <param name="frame">Original frame.</param>
    /// <param name="offset">Parent-space displacement.</param>
    /// <returns>Translated frame.</returns>
    public static CFrame operator -(CFrame frame, Vector3 offset) => frame.WithPosition(frame.Position - offset);

    /// <summary>Reads three position components followed by a row-major three-by-three basis.</summary>
    /// <param name="values">Exactly twelve components in GetComponents order.</param>
    /// <returns>The reconstructed transform.</returns>
    /// <exception cref="ArgumentException">The array does not have twelve entries.</exception>
    public static CFrame FromComponents(float[] values)
    {
        if (values.Length != 12) throw new ArgumentException("Expected twelve CFrame components.", nameof(values));
        return new(new(values[0], values[1], values[2]), new(values[3], values[6], values[9]),
            new(values[4], values[7], values[10]), new(values[5], values[8], values[11]));
    }

    /// <summary>Returns twelve scalars in position then row-major rotation order.</summary>
    /// <returns>A new array suitable for FromComponents.</returns>
    public float[] GetComponents() => [Position.X, Position.Y, Position.Z,
        RightVector.X, UpVector.X, ZVector.X, RightVector.Y, UpVector.Y, ZVector.Y, RightVector.Z, UpVector.Z, ZVector.Z];

    /// <summary>Builds a frame from basis columns, deriving a missing back axis from the normalized cross product.</summary>
    /// <param name="position">Frame origin.</param>
    /// <param name="right">Positive X column.</param>
    /// <param name="up">Positive Y column.</param>
    /// <param name="back">Optional positive Z column.</param>
    /// <returns>The resulting transform.</returns>
    public static CFrame FromMatrix(Vector3 position, Vector3 right, Vector3 up, Vector3? back = null) =>
        new(position, right, up, back ?? right.Cross(up).Unit);

    /// <summary>Composes X, Y and Z rotations in XYZ matrix order using radians.</summary>
    /// <param name="x">X angle in radians.</param>
    /// <param name="y">Y angle in radians.</param>
    /// <param name="z">Z angle in radians.</param>
    /// <returns>Rotation about the origin.</returns>
    public static CFrame FromEulerAnglesXYZ(float x, float y, float z) =>
        FromAxisAngle(new(1, 0, 0), x) * FromAxisAngle(new(0, 1, 0), y) * FromAxisAngle(new(0, 0, 1), z);

    /// <summary>Composes Y, X and Z rotations in YXZ matrix order using radians.</summary>
    /// <param name="x">X angle in radians.</param>
    /// <param name="y">Y angle in radians.</param>
    /// <param name="z">Z angle in radians.</param>
    /// <returns>Rotation about the origin.</returns>
    public static CFrame FromEulerAnglesYXZ(float x, float y, float z) =>
        FromAxisAngle(new(0, 1, 0), y) * FromAxisAngle(new(1, 0, 0), x) * FromAxisAngle(new(0, 0, 1), z);

    /// <summary>Builds a rotation in radians around a nonzero axis.</summary>
    /// <param name="axis">Nonzero axis, normalized internally.</param>
    /// <param name="angle">Signed angle in radians.</param>
    /// <returns>Rotation about the origin.</returns>
    public static CFrame FromAxisAngle(Vector3 axis, float angle)
    {
        var normalized = axis.Unit;
        var sine = MathF.Sin(angle / 2);
        return FromQuaternion(default, normalized.X * sine, normalized.Y * sine, normalized.Z * sine, MathF.Cos(angle / 2));
    }

    /// <summary>Normalizes a nonzero quaternion and combines it with the supplied origin.</summary>
    /// <param name="position">Frame origin.</param>
    /// <param name="x">Quaternion X component.</param>
    /// <param name="y">Quaternion Y component.</param>
    /// <param name="z">Quaternion Z component.</param>
    /// <param name="w">Quaternion scalar component.</param>
    /// <returns>Transform with the normalized orientation.</returns>
    public static CFrame FromQuaternion(Vector3 position, float x, float y, float z, float w)
    {
        var magnitude = MathF.Sqrt(x * x + y * y + z * z + w * w);
        x /= magnitude;
        y /= magnitude;
        z /= magnitude;
        w /= magnitude;
        return new(position,
            new(1 - 2 * (y * y + z * z), 2 * (x * y + z * w), 2 * (x * z - y * w)),
            new(2 * (x * y - z * w), 1 - 2 * (x * x + z * z), 2 * (y * z + x * w)),
            new(2 * (x * z + y * w), 2 * (y * z - x * w), 1 - 2 * (x * x + y * y)));
    }

    /// <summary>Builds a frame looking along the supplied direction with local forward on negative Z.</summary>
    /// <param name="position">Frame origin.</param>
    /// <param name="direction">Nonzero viewing direction.</param>
    /// <param name="up">Reference direction for the top of the frame.</param>
    /// <returns>A transform whose look vector aligns with the direction.</returns>
    public static CFrame LookAlong(Vector3 position, Vector3 direction, Vector3 up)
    {
        var back = direction.Unit * -1;
        var right = up.Cross(back);
        if (right.Magnitude == 0) right = new Vector3(1, 0, 0).Cross(back);
        right = right.Unit;
        return new(position, right, back.Cross(right), back);
    }

    /// <summary>Compares the position and all three axes exactly.</summary>
    /// <param name="other">Value to compare.</param>
    /// <returns>True for equal values.</returns>
    public bool Equals(CFrame other) => Position == other.Position && RightVector == other.RightVector
        && UpVector == other.UpVector && ZVector == other.ZVector;
    /// <inheritdoc/>
    public override bool Equals(object? other) => other is CFrame frame && Equals(frame);
    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Position, RightVector, UpVector, ZVector);
    /// <summary>Tests exact equality of translation and basis.</summary>
    /// <param name="left">Left operand.</param>
    /// <param name="right">Right operand.</param>
    /// <returns>True when the comparison holds.</returns>
    public static bool operator ==(CFrame left, CFrame right) => left.Equals(right);
    /// <summary>Tests for a difference in any frame component.</summary>
    /// <param name="left">Left operand.</param>
    /// <param name="right">Right operand.</param>
    /// <returns>True when the comparison holds.</returns>
    public static bool operator !=(CFrame left, CFrame right) => !left.Equals(right);
}
