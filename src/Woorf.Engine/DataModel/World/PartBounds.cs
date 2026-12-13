using Woorf.Engine.Datatypes;

namespace Woorf.Engine.DataModel;

internal static class PartBounds
{
    internal static CFrame CalculateWorldCenter(ReadOnlySpan<BasePart> parts)
    {
        if (parts.IsEmpty) return CFrame.Identity;
        var minimum = new System.Numerics.Vector3(float.PositiveInfinity);
        var maximum = new System.Numerics.Vector3(float.NegativeInfinity);
        foreach (var part in parts)
        {
            var frame = part.CFrame;
            var half = CalculateHalfExtents(frame, part.Size);
            var position = new System.Numerics.Vector3(frame.Position.X, frame.Position.Y, frame.Position.Z);
            var extent = new System.Numerics.Vector3(half.X, half.Y, half.Z);
            minimum = System.Numerics.Vector3.Min(minimum, position - extent);
            maximum = System.Numerics.Vector3.Max(maximum, position + extent);
        }
        var center = (minimum + maximum) * .5f;
        return new(new Vector3(center.X, center.Y, center.Z));
    }

    internal static (CFrame Frame, Vector3 Size) Calculate(IEnumerable<BasePart> parts, CFrame orientation)
    {
        var rotation = orientation.Rotation;
        var inverse = rotation.Inverse();
        var minimum = new Vector3(float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity);
        var maximum = new Vector3(float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity);
        var hasParts = false;
        foreach (var part in parts)
        {
            hasParts = true;
            var relative = inverse * part.CFrame;
            var extent = CalculateHalfExtents(relative, part.Size);
            var lower = relative.Position - extent;
            var upper = relative.Position + extent;
            minimum = new(MathF.Min(minimum.X, lower.X), MathF.Min(minimum.Y, lower.Y), MathF.Min(minimum.Z, lower.Z));
            maximum = new(MathF.Max(maximum.X, upper.X), MathF.Max(maximum.Y, upper.Y), MathF.Max(maximum.Z, upper.Z));
        }
        if (!hasParts) return (orientation, default);
        var center = rotation.TransformVector((minimum + maximum) * 0.5f);
        return (rotation.WithPosition(center), maximum - minimum);
    }

    internal static Vector3 CalculateHalfExtents(CFrame frame, Vector3 size)
    {
        var half = size * 0.5f;
        return new(
            MathF.Abs(frame.RightVector.X) * half.X + MathF.Abs(frame.UpVector.X) * half.Y + MathF.Abs(frame.ZVector.X) * half.Z,
            MathF.Abs(frame.RightVector.Y) * half.X + MathF.Abs(frame.UpVector.Y) * half.Y + MathF.Abs(frame.ZVector.Y) * half.Z,
            MathF.Abs(frame.RightVector.Z) * half.X + MathF.Abs(frame.UpVector.Z) * half.Y + MathF.Abs(frame.ZVector.Z) * half.Z);
    }
}
