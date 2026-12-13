using Woorf.Engine.Datatypes;

namespace Woorf.Engine.DataModel;

public abstract partial class BasePart
{
    /// <summary>Creates rigid joints on compatible touching block faces.</summary>
    /// <param name="candidates">Optional restriction on neighboring parts.</param>
    public void MakeJoints(IReadOnlySet<BasePart>? candidates = null) => SurfaceJoints.Make(this, candidates);

    private IEnumerable<RigidJoint> ActiveJoints()
    {
        if (SurfaceJoints.Container(this) is not Workspace world) yield break;
        foreach (var joint in world.GetDescendants().OfType<RigidJoint>())
            if (joint.Active) yield return joint;
    }

    /// <summary>Workspace assembly representative, preferring anchored parts and then the largest face.</summary>
    public BasePart? AssemblyRootPart
    {
        get
        {
            if (SurfaceJoints.Container(this) is not Workspace world) return null;
            var members = GetConnectedParts(true).ToHashSet();
            if (members.Count == 0) return this;
            members.Add(this);
            return world.GetDescendants().OfType<BasePart>().Where(members.Contains)
                .MaxBy(part => (part.Anchored, LargestFace(part.Size)));
        }
    }

    private static float LargestFace(Vector3 size) =>
        MathF.Max(size.X * size.Y, MathF.Max(size.Y * size.Z, size.Z * size.X));

    /// <summary>Lists active joints directly attached to this part.</summary>
    /// <returns>A snapshot in workspace traversal order.</returns>
    public RigidJoint[] GetJoints() => ActiveJoints().Where(j => j.Part0 == this || j.Part1 == this).ToArray();

    /// <summary>Finds other parts attached through active rigid joints.</summary>
    /// <param name="recursive">Include indirect connections when true.</param>
    /// <returns>Each connected part once, excluding this part.</returns>
    public BasePart[] GetConnectedParts(bool recursive = false)
    {
        if (!recursive) return GetJoints().Select(j => j.Part0 == this ? j.Part1! : j.Part0!).Distinct().ToArray();
        var edges = ActiveJoints().SelectMany(j => new[] { (j.Part0!, j.Part1!), (j.Part1!, j.Part0!) })
            .ToLookup(edge => edge.Item1, edge => edge.Item2);
        var visited = new HashSet<BasePart> { this };
        var queue = new Queue<BasePart>();
        queue.Enqueue(this);
        while (queue.TryDequeue(out var part))
            foreach (var next in edges[part])
                if (visited.Add(next)) queue.Enqueue(next);
        visited.Remove(this);
        return visited.ToArray();
    }

    /// <summary>Legacy joint surface on the local right face.</summary>
    public GuiEnum RightSurface { get => GetSurface(nameof(RightSurface)); set => SetSurface(nameof(RightSurface), value); }

    /// <summary>Legacy joint surface on the local left face.</summary>
    public GuiEnum LeftSurface { get => GetSurface(nameof(LeftSurface)); set => SetSurface(nameof(LeftSurface), value); }

    /// <summary>Legacy joint surface on the local top face.</summary>
    public GuiEnum TopSurface { get => GetSurface(nameof(TopSurface)); set => SetSurface(nameof(TopSurface), value); }

    /// <summary>Legacy joint surface on the local bottom face.</summary>
    public GuiEnum BottomSurface { get => GetSurface(nameof(BottomSurface)); set => SetSurface(nameof(BottomSurface), value); }

    /// <summary>Legacy joint surface on the local back face.</summary>
    public GuiEnum BackSurface { get => GetSurface(nameof(BackSurface)); set => SetSurface(nameof(BackSurface), value); }

    /// <summary>Legacy joint surface on the local front face.</summary>
    public GuiEnum FrontSurface { get => GetSurface(nameof(FrontSurface)); set => SetSurface(nameof(FrontSurface), value); }
}
