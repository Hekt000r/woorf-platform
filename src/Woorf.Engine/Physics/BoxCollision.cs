using Woorf.Engine.Datatypes;
using SimdVector = System.Numerics.Vector3;

namespace Woorf.Engine.Physics;

internal static class BoxCollision
{
    internal const float Skin = 0.004f;
    internal static bool FindAxis(RigidBody a, RigidBody b, out Vector3 normal, out float depth, out int feature)
    {
        normal = default; depth = float.PositiveInfinity; feature = -1;
        var delta = b.Frame.Position - a.Frame.Position;
        if (a.Frame.Rotation == CFrame.Identity && b.Frame.Rotation == CFrame.Identity)
        {
            for (var axis = 0; axis < 3; axis++)
            {
                var coordinate = axis == 0 ? delta.X : axis == 1 ? delta.Y : delta.Z;
                var overlap = a.Half(axis) + b.Half(axis) - MathF.Abs(coordinate);
                if (overlap < -Skin) return false;
                if (overlap >= depth) continue;
                depth = overlap;
                feature = axis;
                normal = a.Axis(axis) * (coordinate < 0 ? -1 : 1);
            }
            return feature >= 0;
        }
        var axesA = new BoxAxes(a);
        var axesB = new BoxAxes(b);
        var offset = new SimdVector(delta.X, delta.Y, delta.Z);
        for (var index = 0; index < 15; index++)
        {
            var axis = index < 3 ? axesA.Axis(index) : index < 6 ? axesB.Axis(index - 3)
                : SimdVector.Cross(axesA.Axis((index - 6) / 3), axesB.Axis((index - 6) % 3));
            var length = axis.Length();
            if (length < 0.00001f) continue;
            axis /= length;
            var coordinate = SimdVector.Dot(offset, axis);
            var overlap = axesA.Radius(axis) + axesB.Radius(axis) - MathF.Abs(coordinate);
            if (overlap < -Skin) return false;
            if (overlap >= depth) continue;
            depth = overlap;
            feature = index;
            if (coordinate < 0) axis = -axis;
            normal = new(axis.X, axis.Y, axis.Z);
        }
        return feature >= 0;
    }

    private readonly struct BoxAxes
    {
        private readonly SimdVector right, up, back, rowX, rowY, rowZ, half;
        internal BoxAxes(RigidBody body)
        {
            var frame = body.Frame;
            right = new(frame.RightVector.X, frame.RightVector.Y, frame.RightVector.Z);
            up = new(frame.UpVector.X, frame.UpVector.Y, frame.UpVector.Z);
            back = new(frame.ZVector.X, frame.ZVector.Y, frame.ZVector.Z);
            rowX = new(right.X, up.X, back.X);
            rowY = new(right.Y, up.Y, back.Y);
            rowZ = new(right.Z, up.Z, back.Z);
            half = new SimdVector(body.Size.X, body.Size.Y, body.Size.Z) * 0.5f;
        }

        internal SimdVector Axis(int index) => index == 0 ? right : index == 1 ? up : back;
        internal float Radius(SimdVector axis) =>
            SimdVector.Dot(half, SimdVector.Abs(rowX * axis.X + rowY * axis.Y + rowZ * axis.Z));
    }

    internal const int MaxPoints = 8;

    internal static int WritePoints(RigidBody a, RigidBody b, Vector3 normal, int feature, Span<Vector3> points)
    {
        if (feature >= 6)
        {
            points[0] = EdgeContact(a, b, normal, (feature - 6) / 3, (feature - 6) % 3);
            return 1;
        }
        var reference = feature < 3 ? a : b;
        var incident = feature < 3 ? b : a;
        var axis = feature % 3;
        var outward = feature < 3 ? normal : normal * -1;
        var center = reference.Frame.Position + outward * reference.Half(axis);
        // Clipping a convex quad against four planes can add at most four vertices.
        Span<Vector3> polygon = stackalloc Vector3[8];
        Span<Vector3> scratch = stackalloc Vector3[8];
        IncidentFace(incident, outward, polygon);
        var count = 4;
        for (var offset = 1; offset <= 2; offset++)
        {
            var side = (axis + offset) % 3;
            count = Clip(polygon[..count], scratch, center, reference.Axis(side), reference.Half(side));
            count = Clip(scratch[..count], polygon, center, reference.Axis(side) * -1, reference.Half(side));
        }
        var pointCount = 0;
        foreach (var vertex in polygon[..count])
        {
            var penetration = (center - vertex).Dot(outward);
            if (penetration >= -Skin) points[pointCount++] = vertex + outward * (penetration * 0.5f);
        }
        return pointCount;
    }
    private static void IncidentFace(RigidBody body, Vector3 normal, Span<Vector3> polygon)
    {
        var axis = 0;
        for (var index = 1; index < 3; index++)
            if (MathF.Abs(body.Axis(index).Dot(normal)) > MathF.Abs(body.Axis(axis).Dot(normal))) axis = index;
        var direction = body.Axis(axis).Dot(normal) > 0 ? -1 : 1;
        var center = body.Frame.Position + body.Axis(axis) * (body.Half(axis) * direction);
        var u = body.Axis((axis + 1) % 3) * body.Half((axis + 1) % 3);
        var v = body.Axis((axis + 2) % 3) * body.Half((axis + 2) % 3);
        polygon[0] = center + u + v;
        polygon[1] = center - u + v;
        polygon[2] = center - u - v;
        polygon[3] = center + u - v;
    }
    private static int Clip(ReadOnlySpan<Vector3> polygon, Span<Vector3> result, Vector3 center, Vector3 normal, float half)
    {
        var count = 0;
        if (polygon.IsEmpty) return count;
        var previous = polygon[^1]; var previousDistance = (previous - center).Dot(normal) - half;
        foreach (var current in polygon)
        {
            var distance = (current - center).Dot(normal) - half;
            if ((distance <= 0) != (previousDistance <= 0))
                result[count++] = previous + (current - previous) * (previousDistance / (previousDistance - distance));
            if (distance <= 0) result[count++] = current;
            previous = current; previousDistance = distance;
        }
        return count;
    }
    private static Vector3 EdgeCenter(RigidBody body, Vector3 direction, int axis)
    {
        var point = body.Frame.Position;
        for (var index = 0; index < 3; index++)
            if (index != axis) point += body.Axis(index) * (body.Half(index) * (body.Axis(index).Dot(direction) < 0 ? -1 : 1));
        return point;
    }
    private static Vector3 EdgeContact(RigidBody a, RigidBody b, Vector3 normal, int edgeA, int edgeB)
    {
        var centerA = EdgeCenter(a, normal, edgeA); var centerB = EdgeCenter(b, normal * -1, edgeB);
        var u = a.Axis(edgeA); var v = b.Axis(edgeB); var delta = centerA - centerB;
        var dot = u.Dot(v); var divisor = 1 - dot * dot;
        var first = divisor > 1e-8f ? (dot * v.Dot(delta) - u.Dot(delta)) / divisor : 0;
        first = Math.Clamp(first, -a.Half(edgeA), a.Half(edgeA));
        var second = Math.Clamp(v.Dot(delta) + dot * first, -b.Half(edgeB), b.Half(edgeB));
        first = Math.Clamp(dot * second - u.Dot(delta), -a.Half(edgeA), a.Half(edgeA));
        return (centerA + u * first + centerB + v * second) * 0.5f;
    }
}
