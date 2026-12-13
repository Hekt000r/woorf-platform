using Woorf.Engine.Datatypes;

namespace Woorf.Engine.Physics;

internal sealed class StaticColliderIndex
{
    private const int LeafSize = 8;
    private readonly List<Entry> members = [];
    private readonly List<Node> nodes = [];
    private Entry[] ordered = [];

    internal void Synchronize(IReadOnlyList<RigidBody> bodies)
    {
        if (Matches(bodies)) return;
        members.Clear();
        foreach (var body in bodies)
            if (Includes(body)) members.Add(new(body, body.Minimum, body.Maximum));

        Rebuild();
    }

    // Index the full path of deferred bodies so even a deflected fast body can wake them.
    internal void IndexDeferred(List<RigidBody> bodies, float gravityTravel)
    {
        members.Clear();
        foreach (var body in bodies)
        {
            if (body.Motion.NeedsSubsteps || !(body.CanTouch || body.CanCollide)) continue;
            members.Add(new(body,
                new(body.SweptMinimumX, body.SweptMinimumY - gravityTravel, body.SweptMinimumZ),
                new(body.SweptMaximumX, body.SweptMaximumY + gravityTravel, body.SweptMaximumZ)));
        }
        Rebuild();
    }

    private void Rebuild()
    {
        nodes.Clear();
        if (ordered.Length < members.Count) ordered = new Entry[members.Count];
        else Array.Clear(ordered, members.Count, ordered.Length - members.Count);
        if (members.Count == 0) return;
        members.CopyTo(ordered);
        Build(0, members.Count);
    }

    private bool Matches(IReadOnlyList<RigidBody> bodies)
    {
        var index = 0;
        foreach (var body in bodies)
        {
            if (!Includes(body)) continue;
            if (index == members.Count || members[index++] != new Entry(body, body.Minimum, body.Maximum))
                return false;
        }
        return index == members.Count;
    }

    private static bool Includes(RigidBody body) => body.IsAnchored && (body.CanCollide || body.CanTouch);

    private int Build(int start, int count)
    {
        var minimum = ordered[start].Minimum;
        var maximum = ordered[start].Maximum;
        for (var index = start + 1; index < start + count; index++)
        {
            minimum = Min(minimum, ordered[index].Minimum);
            maximum = Max(maximum, ordered[index].Maximum);
        }

        var node = nodes.Count;
        nodes.Add(new(minimum, maximum, start, count, 0));
        if (count <= LeafSize) return node;
        var extent = maximum - minimum;
        var comparer = extent.X >= extent.Y && extent.X >= extent.Z ? OrderX : extent.Y >= extent.Z ? OrderY : OrderZ;
        Array.Sort(ordered, start, count, comparer);
        var leftCount = count / 2;
        // The left child immediately follows its parent in the flat tree.
        Build(start, leftCount);
        var right = Build(start + leftCount, count - leftCount);
        nodes[node] = new(minimum, maximum, start, 0, right);
        return node;
    }

    internal void AddCandidates(RigidBody body, HashSet<RigidBody> added, List<RigidBody> candidates)
    {
        AddCandidates(body, body.Minimum, body.Maximum, added, candidates);
    }

    internal void AddCandidates(RigidBody body, Vector3 minimum, Vector3 maximum,
        HashSet<RigidBody> added, List<RigidBody> candidates)
    {
        if (nodes.Count > 0) Query(0, minimum, maximum, body, added, candidates);
    }

    private void Query(int index, in Vector3 minimum, in Vector3 maximum, RigidBody body,
        HashSet<RigidBody> added, List<RigidBody> candidates)
    {
        var node = nodes[index];
        if (!PhysicsBroadPhase.Overlaps(minimum, maximum, node.Minimum, node.Maximum)) return;
        if (node.Count == 0)
        {
            Query(index + 1, minimum, maximum, body, added, candidates);
            Query(node.Right, minimum, maximum, body, added, candidates);
            return;
        }
        for (var entry = node.Start; entry < node.Start + node.Count; entry++)
        {
            var candidate = ordered[entry];
            if (!candidate.Body.IsAnchored && candidate.Body.Motion.NeedsSubsteps) continue;
            if (!(body.CanCollide && candidate.Body.CanCollide || body.CanTouch && candidate.Body.CanTouch)) continue;
            if (PhysicsBroadPhase.Overlaps(minimum, maximum, candidate.Minimum, candidate.Maximum) &&
                added.Add(candidate.Body))
                candidates.Add(candidate.Body);
        }
    }

    private static Vector3 Min(Vector3 a, Vector3 b) => new(MathF.Min(a.X, b.X), MathF.Min(a.Y, b.Y), MathF.Min(a.Z, b.Z));
    private static Vector3 Max(Vector3 a, Vector3 b) => new(MathF.Max(a.X, b.X), MathF.Max(a.Y, b.Y), MathF.Max(a.Z, b.Z));

    private static readonly IComparer<Entry> OrderX = Comparer<Entry>.Create(static (a, b) =>
        (a.Minimum.X + a.Maximum.X).CompareTo(b.Minimum.X + b.Maximum.X));
    private static readonly IComparer<Entry> OrderY = Comparer<Entry>.Create(static (a, b) =>
        (a.Minimum.Y + a.Maximum.Y).CompareTo(b.Minimum.Y + b.Maximum.Y));
    private static readonly IComparer<Entry> OrderZ = Comparer<Entry>.Create(static (a, b) =>
        (a.Minimum.Z + a.Maximum.Z).CompareTo(b.Minimum.Z + b.Maximum.Z));

    private readonly record struct Entry(RigidBody Body, Vector3 Minimum, Vector3 Maximum);
    private readonly record struct Node(Vector3 Minimum, Vector3 Maximum, int Start, int Count, int Right);
}
