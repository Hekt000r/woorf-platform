using Woorf.Engine.DataModel;
using Woorf.Engine.Datatypes;
using Woorf.Engine.Physics;

namespace Woorf.Engine.Scripting;

internal static class HeadlessRaycast
{
    internal static object? Cast(Instance workspace, object? originValue, object? directionValue, object? options = null)
    {
        if (originValue is not Vector3 origin || directionValue is not Vector3 direction)
            throw new InvalidOperationException("Raycast expects Vector3 origin and direction.");
        if (!float.IsFinite(direction.Magnitude) || !float.IsFinite(origin.Magnitude))
            throw new InvalidOperationException("Raycast expects finite vectors.");
        if (direction.Magnitude == 0) return null;
        var filter = new QueryFilter(options);
        if (FindClosest(workspace, origin, direction, filter) is not { } hit) return null;
        return CreateResult(hit.Part, origin + direction * hit.Fraction, hit.Normal, direction.Magnitude * hit.Fraction);
    }

    internal static LuaTableValue CreateResult(BasePart part, Vector3 position, Vector3 normal, double distance) => new(
        [new("Instance", part), new("Position", position), new("Normal", normal), new("Distance", distance), new("Material", part.Material)]);

    internal static Vector3? FindHitPosition(Instance workspace, Vector3 origin, Vector3 direction, Instance? ignored)
    {
        var hit = FindClosest(workspace, origin, direction, new QueryFilter(null), ignored);
        return hit is { } result ? origin + direction * result.Fraction : null;
    }

    private static (BasePart Part, float Fraction, Vector3 Normal)? FindClosest(
        Instance workspace, Vector3 origin, Vector3 direction, QueryFilter filter, Instance? ignored = null)
    {
        BasePart? closest = null;
        var fraction = float.PositiveInfinity;
        var normal = new Vector3();
        foreach (var part in workspace.GetDescendants().OfType<BasePart>())
        {
            if (!filter.Allows(part) || ignored is not null && part.IsDescendantOf(ignored)) continue;
            var inverse = part.CFrame.Inverse();
            var localOrigin = inverse.TransformPoint(origin); var localDirection = inverse.TransformVector(direction);
            var isHit = part is Part { Shape: PartType.Ball }
                ? ShapeQueries.RaySphere(localOrigin, localDirection, MathF.Min(part.Size.X, MathF.Min(part.Size.Y, part.Size.Z)) * 0.5f, out var hit, out var localNormal)
                : Intersect(localOrigin, localDirection, part.Size / 2, out hit, out localNormal);
            if (!isHit || hit >= fraction) continue;
            fraction = hit; closest = part; normal = part.CFrame.TransformVector(localNormal);
        }
        return closest is null ? null : (closest, fraction, normal);
    }

    private static bool Intersect(Vector3 origin, Vector3 direction, Vector3 half, out float hit, out Vector3 normal)
    {
        hit = 0; normal = new Vector3();
        var exit = 1f;
        ReadOnlySpan<(float Position, float Delta, float Bound, Vector3 Axis)> coordinates = stackalloc[]
        {
            (origin.X, direction.X, half.X, new Vector3(1, 0, 0)),
            (origin.Y, direction.Y, half.Y, new Vector3(0, 1, 0)),
            (origin.Z, direction.Z, half.Z, new Vector3(0, 0, 1)),
        };
        foreach (var (position, delta, bound, axis) in coordinates)
        {
            if (MathF.Abs(delta) < 1e-8f) { if (position < -bound || position > bound) return false; continue; }
            var near = (-bound - position) / delta;
            var far = (bound - position) / delta;
            var surface = axis * -1;
            if (near > far) { (near, far) = (far, near); surface = axis; }
            if (near > hit) { hit = near; normal = surface; }
            exit = MathF.Min(exit, far);
            if (hit > exit) return false;
        }
        return hit >= 0 && hit <= 1;
    }
}
