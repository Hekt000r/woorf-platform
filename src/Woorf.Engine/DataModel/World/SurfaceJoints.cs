using Woorf.Engine.Datatypes;
using Woorf.Engine.Physics;

namespace Woorf.Engine.DataModel;

internal static class SurfaceJoints
{
    // Legacy place coordinates can drift several thousandths of a stud after export.
    private const float FaceTolerance = 0.01f;

    // Local +X, -X, +Y, -Y, +Z, -Z.
    internal static readonly string[] Faces =
        ["RightSurface", "LeftSurface", "TopSurface", "BottomSurface", "BackSurface", "FrontSurface"];

    internal static Instance Container(Instance item)
    {
        while (item is not Workspace && item.Parent != null) item = item.Parent;
        return item;
    }

    internal static void Make(Instance owner, IReadOnlySet<BasePart>? candidates = null)
    {
        if (Container(owner) is not Workspace container) return;
        var existing = new HashSet<(BasePart, BasePart)>();
        foreach (var joint in container.GetDescendants().OfType<RigidJoint>())
            if (joint.Part0 is { } a && joint.Part1 is { } b) existing.Add((a, b));

        var targets = owner is BasePart one ? new HashSet<BasePart> { one } : owner.GetDescendants().OfType<BasePart>().ToHashSet();
        if (targets.Count == 0) return;
        var boxes = new List<(BasePart Part, RigidBody Box)>();
        foreach (var part in container.GetDescendants().OfType<BasePart>())
        {
            if (part is Part { Shape: PartType.Ball } || candidates != null && part != owner && !candidates.Contains(part)) continue;
            var box = new RigidBody(boxes.Count) { Frame = part.CFrame, Size = part.Size };
            box.UpdateBounds();
            boxes.Add((part, box));
        }

        // Sweep on X so large maps don't need a face test for every pair.
        boxes.Sort((a, b) => a.Box.Minimum.X.CompareTo(b.Box.Minimum.X));
        for (var i = 0; i < boxes.Count; i++)
        {
            var (first, a) = boxes[i];
            for (var j = i + 1; j < boxes.Count; j++)
            {
                var (second, b) = boxes[j];
                if (b.Minimum.X > a.Maximum.X + FaceTolerance) break;
                if (!targets.Contains(first) && !targets.Contains(second)) continue;
                if (b.Minimum.Y > a.Maximum.Y + FaceTolerance || a.Minimum.Y > b.Maximum.Y + FaceTolerance ||
                    b.Minimum.Z > a.Maximum.Z + FaceTolerance || a.Minimum.Z > b.Maximum.Z + FaceTolerance) continue;
                if (existing.Contains((first, second)) || existing.Contains((second, first))) continue;
                if (Contact(a, b) is not { } faces) continue;
                var kind = Match(first.GetSurface(Faces[faces.First]).Name, second.GetSurface(Faces[faces.Second]).Name);
                if (kind == null || first.IsDestroyed || second.IsDestroyed) continue;
                var axis = faces.First / 2;
                var normal = a.Axis(axis) * (faces.First % 2 == 0 ? 1 : -1);
                var origin = a.Frame.Position + normal * a.Half(axis);
                var up = a.Axis((axis + 1) % 3);
                var contact = new CFrame(origin, up.Cross(normal), up, normal);
                var joint = new RigidJoint(kind)
                {
                    Part0 = first, Part1 = second,
                    C0 = a.Frame.Inverse() * contact, C1 = b.Frame.Inverse() * contact
                };
                joint.Parent = targets.Contains(first) ? first : second;
            }
        }
    }

    private static string? Match(string a, string b)
    {
        // The managed solver currently holds rotational joints at their initial angle.
        if (a == "Hinge" || b == "Hinge") return "Rotate";
        if (a == "Motor" || b == "Motor") return "RotateV";
        if (a == "SteppingMotor" || b == "SteppingMotor") return "RotateP";
        if (a == "Weld" || b == "Weld") return "Weld";
        if (a == "Glue" || b == "Glue") return "Glue";
        if (a is "Studs" or "Inlet" or "Universal" && b is "Studs" or "Inlet" or "Universal" &&
            (a != b || a == "Universal")) return "Snap";
        return null;
    }

    private static (int First, int Second)? Contact(RigidBody a, RigidBody b)
    {
        var delta = b.Frame.Position - a.Frame.Position;
        for (var i = 0; i < 3; i++)
        {
            var normal = a.Axis(i);
            var distance = normal.Dot(delta);
            for (var j = 0; j < 3; j++)
            {
                var alignment = normal.Dot(b.Axis(j));
                if (MathF.Abs(alignment) < 0.999999f ||
                    MathF.Abs(MathF.Abs(distance) - a.Half(i) - b.Half(j)) > FaceTolerance) continue;
                if (Overlaps(a, i, b, j, delta) && Overlaps(b, j, a, i, delta))
                    return (2 * i + (distance < 0 ? 1 : 0), 2 * j + (distance * alignment > 0 ? 1 : 0));
            }
        }
        return null;
    }

    // Project both rectangles onto each in-plane edge axis. Edge-only contact has zero area.
    private static bool Overlaps(RigidBody a, int faceA, RigidBody b, int faceB, Vector3 delta)
    {
        for (var i = 0; i < 3; i++)
        {
            if (i == faceA) continue;
            var axis = a.Axis(i);
            var span = a.Half(i);
            for (var j = 0; j < 3; j++)
                if (j != faceB) span += MathF.Abs(axis.Dot(b.Axis(j))) * b.Half(j);
            if (span - MathF.Abs(axis.Dot(delta)) <= 0.0001f) return false;
        }
        return true;
    }
}
