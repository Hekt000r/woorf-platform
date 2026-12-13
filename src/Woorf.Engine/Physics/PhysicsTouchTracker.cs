using Woorf.Engine.DataModel;
using Woorf.Engine.Datatypes;

namespace Woorf.Engine.Physics;

internal sealed class PhysicsTouchTracker(Workspace workspace) : IDisposable
{
    private Dictionary<RigidBody, BasePart> parts = [];
    private IReadOnlyDictionary<BasePart, RigidBody>? bodiesByPart;
    private Dictionary<BasePart, List<BasePart>> publishedTouches = [];
    private readonly PhysicsBodyOrder bodyOrder = new(static body => body.CanTouch || body.CanCollide);
    private HashSet<Pair> pairs = [], scratchPairs = [];
    private readonly List<Pair> deferred = [];
    private readonly HashSet<Pair> suppressed = [];
    private readonly List<(Pair Pair, bool IsBeginning)> pending = [];

    internal void Synchronize(IReadOnlyDictionary<BasePart, RigidBody> bodies, HashSet<BasePart> changed)
    {
        foreach (var removed in parts.Values.Except(bodies.Keys)) removed.SetTouchingParts([]);
        parts = bodies.ToDictionary(entry => entry.Value, entry => entry.Key);
        bodiesByPart = bodies;
        bodyOrder.Reset();
        scratchPairs.Clear();
        if (changed.Count > 0) FindPairs(bodies.Values.ToArray(), changed);
        pairs.RemoveWhere(pair => !IsPresent(pair) || Affects(pair, changed) && !scratchPairs.Contains(pair));
        suppressed.RemoveWhere(pair => !IsPresent(pair) || Affects(pair, changed) && !scratchPairs.Contains(pair));
        foreach (var pair in scratchPairs)
        {
            if (pairs.Add(pair)) suppressed.Add(pair);
        }
    }

    internal void Capture(IReadOnlyList<RigidBody> bodies, IReadOnlySet<RigidBody> moved)
    {
        BeginCapture();
        FindPairs(bodies);
        CompleteCapture(moved);
    }

    // A partial pass cannot report separation for a pair it did not simulate.
    internal void DeferInactivePairs()
    {
        scratchPairs.Clear();
        foreach (var pair in pairs)
        {
            if (IsSubstepping(pair)) scratchPairs.Add(pair);
            else deferred.Add(pair);
        }
        (pairs, scratchPairs) = (scratchPairs, pairs);
    }

    private bool IsSubstepping(Pair pair) => IsActive(bodiesByPart![pair.A]) && IsActive(bodiesByPart[pair.B]);
    private static bool IsActive(RigidBody body) => body.IsAnchored || body.Motion.NeedsSubsteps;

    internal void RestorePairs(bool all)
    {
        var retained = 0;
        for (var i = 0; i < deferred.Count; i++)
        {
            var pair = deferred[i];
            if (all || IsSubstepping(pair)) pairs.Add(pair);
            else deferred[retained++] = pair;
        }
        deferred.RemoveRange(retained, deferred.Count - retained);
    }

    internal void BeginCapture() => scratchPairs.Clear();

    internal void RecordPair(RigidBody a, RigidBody b) =>
        scratchPairs.Add(a.Id < b.Id ? new(parts[a], parts[b]) : new(parts[b], parts[a]));

    internal void CompleteCapture(IReadOnlySet<RigidBody> moved)
    {
        foreach (var pair in pairs)
            if (!scratchPairs.Contains(pair) && !suppressed.Remove(pair)) pending.Add((pair, false));
        foreach (var pair in scratchPairs)
        {
            if (!pairs.Contains(pair) || suppressed.Contains(pair) &&
                (moved.Contains(bodiesByPart![pair.A]) || moved.Contains(bodiesByPart[pair.B])))
            {
                pending.Add((pair, true));
                suppressed.Remove(pair);
            }
        }
        (pairs, scratchPairs) = (scratchPairs, pairs);
    }

    internal void Publish()
    {
        var snapshots = new Dictionary<BasePart, TouchSnapshot>();
        foreach (var pair in pairs) CapturePair(pair);
        foreach (var (pair, _) in pending) CapturePair(pair);
        var current = pairs.Where(pair => IsCurrent(pair, snapshots)).ToArray();
        var touching = new Dictionary<BasePart, List<BasePart>>();
        foreach (var pair in current)
        {
            if (!touching.TryGetValue(pair.A, out var neighborsA)) touching[pair.A] = neighborsA = [];
            if (!touching.TryGetValue(pair.B, out var neighborsB)) touching[pair.B] = neighborsB = [];
            neighborsA.Add(pair.B);
            neighborsB.Add(pair.A);
        }
        foreach (var part in publishedTouches.Keys)
            if (!touching.ContainsKey(part)) part.SetTouchingParts([]);
        foreach (var (part, neighbors) in touching)
            part.SetTouchingParts(neighbors);
        publishedTouches = touching;
        var notifications = pending.ToArray();
        pending.Clear();
        foreach (var (pair, isBeginning) in notifications)
        {
            if (!CanDispatch(pair, snapshots)) continue;
            (isBeginning ? pair.A.Touched : pair.A.TouchEnded).Fire(pair.B);
            if (!CanDispatch(pair, snapshots)) continue;
            (isBeginning ? pair.B.Touched : pair.B.TouchEnded).Fire(pair.A);
        }

        void CapturePair(Pair pair)
        {
            CapturePart(pair.A);
            CapturePart(pair.B);
        }

        void CapturePart(BasePart part)
        {
            if (snapshots.ContainsKey(part) || bodiesByPart is null || !bodiesByPart.TryGetValue(part, out var body)) return;
            // A weld can fix the body in place while the part's Anchored property is false.
            snapshots.Add(part, new(body.PublishedFrame, body.Size, part.Parent, part.Anchored, body.CanTouch));
        }
    }

    private void FindPairs(IReadOnlyList<RigidBody> bodies, IReadOnlySet<BasePart>? changed = null)
    {
        var sorted = bodyOrder.Sort(bodies);
        var nextDynamic = bodyOrder.FindNextDynamic(sorted);
        for (var index = 0; index < sorted.Length; index++)
        {
            var a = sorted[index];
            for (var other = a.IsAnchored ? nextDynamic[index + 1] : index + 1; other < sorted.Length && sorted[other].Minimum.X <= a.Maximum.X + BoxCollision.Skin; other = a.IsAnchored ? nextDynamic[other + 1] : other + 1)
            {
                var b = sorted[other];
                if (changed is not null && !changed.Contains(parts[a]) && !changed.Contains(parts[b])) continue;
                if (!a.IsAnchored || !b.IsAnchored) AddPair(a, b);
            }
        }
    }

    private void AddPair(RigidBody a, RigidBody b)
    {
        if (a.Motion == b.Motion || !(a.CanTouch && b.CanTouch || a.CanCollide && b.CanCollide)) return;
        if (!PhysicsBroadPhase.Overlaps(a, b)) return;
        if (AreTouching(a, b)) RecordPair(a, b);
    }

    internal static bool AreTouching(RigidBody a, RigidBody b)
    {
        if (a.Shape == PartType.Block && b.Shape == PartType.Block)
            return BoxCollision.FindAxis(a, b, out _, out _, out _);
        Span<Vector3> points = stackalloc Vector3[BoxCollision.MaxPoints];
        return ShapeCollision.Find(a, b, points, out _, out _, out _);
    }

    private bool CanDispatch(Pair pair, IReadOnlyDictionary<BasePart, TouchSnapshot> snapshots) =>
        pair.A.CanTouch && pair.B.CanTouch && IsCurrent(pair, snapshots);

    private bool IsCurrent(Pair pair, IReadOnlyDictionary<BasePart, TouchSnapshot> snapshots) => IsPresent(pair)
        && snapshots.TryGetValue(pair.A, out var a) && TouchSnapshot.Capture(pair.A) == a
        && snapshots.TryGetValue(pair.B, out var b) && TouchSnapshot.Capture(pair.B) == b;

    private bool IsPresent(Pair pair) => !pair.A.IsDestroyed && !pair.B.IsDestroyed
        && pair.A.IsDescendantOf(workspace) && pair.B.IsDescendantOf(workspace);
    private static bool Affects(Pair pair, IReadOnlySet<BasePart> changed) => changed.Contains(pair.A) || changed.Contains(pair.B);

    public void Dispose()
    {
        foreach (var part in parts.Values) part.SetTouchingParts([]);
        parts.Clear(); pairs.Clear(); scratchPairs.Clear(); suppressed.Clear(); pending.Clear();
    }

    private readonly record struct Pair(BasePart A, BasePart B);
    private readonly record struct TouchSnapshot(CFrame Frame, Vector3 Size, Instance? Parent, bool Anchored, bool CanTouch)
    {
        internal static TouchSnapshot Capture(BasePart part) => new(part.CFrame, part.Size, part.Parent, part.Anchored, part.CanTouch);
    }
}
