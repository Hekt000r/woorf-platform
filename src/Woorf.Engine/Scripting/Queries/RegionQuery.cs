using Woorf.Engine.DataModel;
using Woorf.Engine.Datatypes;

namespace Woorf.Engine.Scripting;

internal static class RegionQuery
{
    internal static IEnumerable<BasePart> Find(Instance workspace, Vector3 center, Vector3 size,
        QueryFilter filter, int limit)
    {
        if (!float.IsFinite(center.Magnitude) || !float.IsFinite(size.Magnitude))
            throw new ArgumentException("Expected finite Region3 bounds.");
        var half = size * .5f;
        foreach (var part in workspace.GetDescendants().OfType<BasePart>())
        {
            if (!filter.Allows(part)) continue;
            var distance = part.Position - center;
            var extent = half + PartBounds.CalculateHalfExtents(part.CFrame, part.Size);
            if (MathF.Abs(distance.X) > extent.X || MathF.Abs(distance.Y) > extent.Y ||
                MathF.Abs(distance.Z) > extent.Z) continue;
            yield return part;
            if (limit > 0 && --limit == 0) yield break;
        }
    }
}
