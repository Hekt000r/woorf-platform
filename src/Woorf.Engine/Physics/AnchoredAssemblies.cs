using Woorf.Engine.DataModel;

namespace Woorf.Engine.Physics;

internal static class AnchoredAssemblies
{
    internal static HashSet<BasePart> FindParts(ICollection<BasePart> parts, IEnumerable<RigidJoint> joints, Action<BasePart, int>? detached = null)
    {
        if (detached == null && !parts.Any(static part => part.Anchored)) return [];

        var indices = new Dictionary<BasePart, int>(parts.Count);
        var parents = new int[parts.Count];
        var anchored = new bool[parts.Count];
        Array.Fill(parents, -1);
        foreach (var part in parts)
        {
            var index = indices.Count;
            indices.Add(part, index);
            anchored[index] = part.Anchored;
        }
        foreach (var joint in joints)
        {
            if (!joint.IsActive || joint.Part0 is not { } a || joint.Part1 is not { } b ||
                !indices.TryGetValue(a, out var first) || !indices.TryGetValue(b, out var second)) continue;
            Union(parents, anchored, first, second);
        }

        var fixedParts = new HashSet<BasePart>();
        foreach (var (part, index) in indices)
        {
            var root = FindRoot(parents, index);
            if (anchored[root]) fixedParts.Add(part);
            else if (parents[root] < -1) detached?.Invoke(part, root);
        }
        return fixedParts;
    }

    private static void Union(int[] parents, bool[] anchored, int first, int second)
    {
        var a = FindRoot(parents, first);
        var b = FindRoot(parents, second);
        if (a == b) return;
        // Roots store the negative component size, so the smaller tree joins the larger.
        if (parents[a] > parents[b]) (a, b) = (b, a);
        parents[a] += parents[b];
        parents[b] = a;
        anchored[a] |= anchored[b];
    }

    private static int FindRoot(int[] parents, int index)
    {
        while (parents[index] >= 0)
        {
            var parent = parents[index];
            if (parents[parent] >= 0) parents[index] = parents[parent];
            index = parent;
        }
        return index;
    }
}
