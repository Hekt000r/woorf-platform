namespace Woorf.Engine.Physics;

internal sealed class PhysicsBodyOrder(Func<RigidBody, bool> include, bool swept = false)
{
    private readonly List<RigidBody> previousBodies = [], sortedBodies = [];
    private readonly Comparison<RigidBody> compare = swept ? CompareSwept : CompareCurrent;
    private int[] nextDynamic = [];

    internal int[] FindNextDynamic(ReadOnlySpan<RigidBody> sorted)
    {
        if (nextDynamic.Length <= sorted.Length) nextDynamic = new int[Math.Max(sorted.Length + 1, nextDynamic.Length * 2)];
        nextDynamic[sorted.Length] = sorted.Length;
        for (var index = sorted.Length - 1; index >= 0; index--)
            nextDynamic[index] = sorted[index].IsAnchored ? nextDynamic[index + 1] : index;
        return nextDynamic;
    }
    private static int CompareSwept(RigidBody a, RigidBody b) =>
        Compare(a, b, a.SweptMinimumX.CompareTo(b.SweptMinimumX));

    private static int CompareCurrent(RigidBody a, RigidBody b) =>
        Compare(a, b, a.Minimum.X.CompareTo(b.Minimum.X));

    private static int Compare(RigidBody a, RigidBody b, int order) =>
        order != 0 ? order : a.Id.CompareTo(b.Id);

    internal void Reset()
    {
        previousBodies.Clear();
        sortedBodies.Clear();
    }

    internal ReadOnlySpan<RigidBody> Sort(IReadOnlyList<RigidBody> bodies)
    {
        var hasSameBodies = bodies.Count == previousBodies.Count;
        for (var index = 0; hasSameBodies && index < bodies.Count; index++)
            hasSameBodies = bodies[index] == previousBodies[index];
        if (!hasSameBodies)
        {
            Reset();
            for (var index = 0; index < bodies.Count; index++)
            {
                var body = bodies[index];
                previousBodies.Add(body);
                if (include(body)) sortedBodies.Add(body);
            }
        }
        var sorted = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(sortedBodies);
        if (!hasSameBodies)
        {
            sorted.Sort(compare);
            return sorted;
        }
        var remainingShifts = sorted.Length;
        for (var index = 1; index < sorted.Length; index++)
        {
            var body = sorted[index];
            var position = index;
            while (position > 0 && compare(body, sorted[position - 1]) < 0)
            {
                sorted[position] = sorted[position - 1];
                position--;
                if (--remainingShifts == 0) break;
            }
            sorted[position] = body;
            if (remainingShifts != 0) continue;
            sorted.Sort(compare);
            break;
        }
        return sorted;
    }
}
