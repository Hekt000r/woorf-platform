using System.Runtime.InteropServices;
using Woorf.Engine.Datatypes;

namespace Woorf.Engine.Physics;

internal sealed class PhysicsSolver
{
    private bool densePreview;
    private readonly StaticColliderIndex deferred = new();
    private readonly List<RigidBody> refined = [];
    private readonly List<RigidBody> nearby = [];
    private readonly HashSet<RigidBody> promoted = [];
    private readonly PhysicsBodyOrder refinedOrder = new(static body => body.CanCollide || body.CanTouch);
    private readonly HashSet<RigidBody> moved = [];
    private readonly List<ContactConstraint> constraints = [];
    private readonly List<Vector3> contactPoints = [];
    private readonly List<(RigidBody A, RigidBody B, Vector3 Normal, float Depth, int Count)> pairs = [];
    private readonly List<BodyContact> result = [];
    private readonly StaticColliderIndex staticColliders = new();
    private readonly HashSet<CompoundBody> compounds = [];
    private readonly List<RigidBody> dynamicBodies = [];
    private readonly List<RigidBody> candidates = [];
    private readonly HashSet<RigidBody> candidateStatics = [];

    // Contacts are consumed before the next step on this solver.
    internal IReadOnlyList<BodyContact> Step(IReadOnlyList<RigidBody> bodies, float gravity, float step,
        PhysicsBodyOrder? bodyOrder = null, bool hasStaticBounds = false, PhysicsBodyOrder? sweptOrder = null,
        PhysicsTouchTracker? touches = null)
    {
        bodyOrder ??= new(static body => body.CanCollide || body.CanTouch);
        if (!hasStaticBounds)
            foreach (var body in bodies) if (body.IsAnchored) body.UpdateBounds();
        PrepareCandidates(bodies);
        return StepDynamic(dynamicBodies, gravity, step, bodyOrder, sweptOrder, touches);
    }

    internal void SynchronizeStatic(List<RigidBody> bodies) => staticColliders.Synchronize(bodies);

    internal IReadOnlyList<BodyContact> StepDynamic(List<RigidBody> active, float gravity, float step,
        PhysicsBodyOrder bodyOrder, PhysicsBodyOrder? sweptOrder, PhysicsTouchTracker? touches, bool densePreview = false)
    {
        this.densePreview = densePreview;
        PrepareCompounds(active);
        var subdivisions = CollisionSubsteps.Calculate(active, gravity, step, true, sweptOrder,
            staticColliders, candidates, candidateStatics);
        if (subdivisions > 1) subdivisions = PrepareRefinement(active, subdivisions);
        var interval = step / subdivisions;
        if (subdivisions > 1)
        {
            deferred.IndexDeferred(active, MathF.Abs(gravity * step * step));
            touches?.DeferInactivePairs();
            for (var index = 1; index < subdivisions; index++)
            {
                PreparePass(refined, gravity, interval, interval * index, touches);
                ResolvePass(refinedOrder, touches, gravity, step);
            }
            touches?.RestorePairs(true);
        }
        PreparePass(active, gravity, interval, step, touches, final: true);
        ResolvePass(bodyOrder, touches, gravity, step);
        return CaptureContacts();
    }

    private int PrepareRefinement(List<RigidBody> active, int subdivisions)
    {
        promoted.Clear();
        refined.Clear();
        foreach (var body in active)
            if (body.Motion.NeedsSubsteps) refined.Add(body);
        // One thin spinning fragment can otherwise force a whole collapse
        // through 64 passes. Keep full precision for isolated fast impacts.
        return densePreview && refined.Count >= 32 ? Math.Min(subdivisions, 3) : subdivisions;
    }

    private void PrepareCompounds(IReadOnlyList<RigidBody> bodies)
    {
        compounds.Clear();
        foreach (var body in bodies)
        {
            if (body.Compound is not { } compound || body.IsAnchored) continue;
            if (compounds.Add(compound)) compound.Members.Clear();
            compound.Members.Add(body);
        }
        foreach (var compound in compounds) compound.BeginStep();
    }

    private void PrepareCandidates(IReadOnlyList<RigidBody> bodies)
    {
        staticColliders.Synchronize(bodies);
        dynamicBodies.Clear();
        foreach (var body in bodies)
        {
            if (!body.IsAnchored) dynamicBodies.Add(body);
            else if (body.IsRotationLocked) body.AngularVelocity = default;
        }
    }

    private void PreparePass(List<RigidBody> bodies, float gravity, float interval, float elapsed,
        PhysicsTouchTracker? touches, bool final = false)
    {
        moved.Clear();
        candidates.Clear();
        candidateStatics.Clear();
        nearby.Clear();
        foreach (var compound in compounds)
        {
            if (!compound.Active) continue;
            var motion = compound.Motion;
            if (final || motion.NeedsSubsteps)
                motion.Integrate(gravity, motion.NeedsSubsteps ? interval : elapsed);
        }
        // Newly reached bodies participate immediately. Search from them after
        // the impulse has changed their path, avoiding a flood through resting piles.
        var originalCount = bodies.Count;
        var next = 0;
        for (var i = 0; i < bodies.Count; i++)
        {
            var body = bodies[i];
            var previous = body.Frame;
            if (body.Compound is { Active: true } compound) compound.UpdateMember(body);
            else
            {
                var catchUp = final ? !body.NeedsSubsteps : i >= originalCount;
                body.Integrate(gravity, catchUp ? elapsed : interval);
            }
            body.Motion.ContactCount = body.Motion.VerticalContacts = 0;
            body.Motion.SupportImpulse = 0;
            body.Motion.CorrectionOrigin = body.Motion.Frame.Position;
            if (touches is not null && previous != body.Frame) moved.Add(body);
            if (!(body.CanCollide || body.CanTouch)) continue;
            body.UpdateBounds();
            candidates.Add(body);
            staticColliders.AddCandidates(body, candidateStatics, candidates);
            if (final || i >= originalCount) continue;
            deferred.AddCandidates(body, promoted, nearby);
            while (next < nearby.Count)
            {
                var other = nearby[next++];
                var motion = other.Motion;
                if (motion.NeedsSubsteps) continue;
                motion.NeedsSubsteps = true;
                if (other.Compound is { Active: true } assembly)
                {
                    motion.Integrate(gravity, elapsed);
                    refined.AddRange(assembly.Members);
                }
                else refined.Add(other);
            }
        }
        if (!final && bodies.Count != originalCount) touches?.RestorePairs(false);
    }

    private void ResolvePass(PhysicsBodyOrder bodyOrder, PhysicsTouchTracker? touches, float gravity, float fixedStep)
    {
        FindContacts(bodyOrder, touches, MathF.Max(1, MathF.Abs(gravity) * fixedStep * 2));
        SolveConstraints();
        foreach (var pair in pairs)
        {
            var a = pair.A.Motion;
            var b = pair.B.Motion;
            var depth = pair.Depth;
            // Resolve vertical character contacts in one step, accounting for
            // corrections already made against adjacent floor or ceiling tiles.
            var isVerticalSupport = MathF.Abs(pair.Normal.Y) > 0.999f &&
                (a.IsRotationLocked && b.IsAnchored || b.IsRotationLocked && a.IsAnchored);
            if (isVerticalSupport || a != pair.A || b != pair.B)
            {
                var shiftA = a.IsAnchored ? default : a.Frame.Position - a.CorrectionOrigin;
                var shiftB = b.IsAnchored ? default : b.Frame.Position - b.CorrectionOrigin;
                depth -= (shiftB - shiftA).Dot(pair.Normal);
            }
            var inverseMass = a.InverseMass + b.InverseMass;
            var fraction = isVerticalSupport ? 1f : 0.8f;
            var correction = pair.Normal * (fraction * MathF.Max(0, depth - 0.002f) / inverseMass);
            if (!a.IsAnchored) a.Frame = a.Frame.WithPosition(a.Frame.Position - correction * a.InverseMass);
            if (!b.IsAnchored) b.Frame = b.Frame.WithPosition(b.Frame.Position + correction * b.InverseMass);
        }
        foreach (var compound in compounds)
            if (compound.Active) foreach (var member in compound.Members) compound.UpdateMember(member);
    }

    private IReadOnlyList<BodyContact> CaptureContacts()
    {
        result.Clear();
        Span<Vector3> points = stackalloc Vector3[BoxCollision.MaxPoints];
        foreach (var pair in pairs)
        {
            // Only character controllers consume corrected manifolds in preview.
            // Collision response and touch events already used every pair.
            if (densePreview && !pair.A.IsRotationLocked && !pair.B.IsRotationLocked) continue;
            if (!ShapeCollision.Find(pair.A, pair.B, points, out var count, out var normal, out var depth)) continue;
            foreach (var point in points[..count]) result.Add(new(pair.A, pair.B, point, normal, -depth));
        }
        return result;
    }

    private void FindContacts(PhysicsBodyOrder bodyOrder, PhysicsTouchTracker? touches, float bounceThreshold)
    {
        var sorted = bodyOrder.Sort(candidates);
        contactPoints.Clear();
        pairs.Clear();
        touches?.BeginCapture();
        Span<Vector3> points = stackalloc Vector3[BoxCollision.MaxPoints];
        var nextDynamic = bodyOrder.FindNextDynamic(sorted);
        for (var index = 0; index < sorted.Length; index++)
        {
            var a = sorted[index];
            for (var other = a.IsAnchored ? nextDynamic[index + 1] : index + 1; other < sorted.Length && sorted[other].Minimum.X <= a.Maximum.X + BoxCollision.Skin; other = a.IsAnchored ? nextDynamic[other + 1] : other + 1)
            {
                var b = sorted[other];
                if (a.Motion == b.Motion || a.IsAnchored && b.IsAnchored || !Overlaps(a, b)) continue;
                if (!a.CanCollide || !b.CanCollide)
                {
                    if (touches is not null && a.CanTouch && b.CanTouch && PhysicsTouchTracker.AreTouching(a, b))
                        touches.RecordPair(a, b);
                    continue;
                }
                if (!ShapeCollision.Find(a, b, points, out var count, out var normal, out var depth)) continue;
                touches?.RecordPair(a, b);
                if (!a.IsAnchored) CountContact(a.Motion, normal);
                if (!b.IsAnchored) CountContact(b.Motion, normal);
                contactPoints.AddRange(points[..count]);
                pairs.Add((a, b, normal, depth, count));
            }
        }
        touches?.CompleteCapture(moved);
        foreach (var pair in pairs)
            if (pair.Count == 4 && MathF.Abs(pair.Normal.Y) == 1 && (pair.A.IsAnchored || pair.B.IsAnchored))
                BalanceSupport(pair.A, pair.B, pair.Normal, bounceThreshold);
        BuildConstraints(bounceThreshold);
    }

    private static void CountContact(RigidBody body, Vector3 normal)
    {
        body.ContactCount++;
        if (normal.Y != 0) body.VerticalContacts++;
    }

    private void BuildConstraints(float bounceThreshold)
    {
        constraints.Clear();
        var start = 0;
        foreach (var pair in pairs)
        {
            var points = CollectionsMarshal.AsSpan(contactPoints).Slice(start, pair.Count);
            start += pair.Count;
            var body = pair.A.IsAnchored ? pair.B : pair.A;
            var support = pair.Normal.Y == 0 ? 0 : body.SupportImpulse;
            if (support > 0 && body.ContactCount == 1) continue;
            foreach (var point in points)
                constraints.Add(new(pair.A, pair.B, pair.Normal, point, bounceThreshold, support));
        }
    }

    // With the entire footprint supported, a purely vertical load can be balanced
    // through the center of mass. Keep all four points for contact publication.
    private static void BalanceSupport(RigidBody a, RigidBody b, Vector3 normal, float bounceThreshold)
    {
        var body = a.IsAnchored ? b : a;
        var floor = a.IsAnchored ? a : b;
        if (body.Motion != body || body.VerticalContacts != 1 || body.AngularVelocity != default ||
            floor.AngularVelocity != default || floor.LinearVelocity != default ||
            body.Frame.Rotation != CFrame.Identity || floor.Frame.Rotation != CFrame.Identity ||
            body.Minimum.X < floor.Minimum.X || body.Maximum.X > floor.Maximum.X ||
            body.Minimum.Z < floor.Minimum.Z || body.Maximum.Z > floor.Maximum.Z) return;
        var velocity = body.LinearVelocity;
        if (velocity.X != 0 || velocity.Z != 0 || MathF.Abs(velocity.Y) > bounceThreshold) return;
        if (velocity.Y * (a.IsAnchored ? normal.Y : -normal.Y) >= 0) return;
        // Seed equal impulses at the four corners. Side impacts can still adjust
        // the load, friction and torque through the usual iterative constraints.
        body.SupportImpulse = MathF.Abs(velocity.Y) * 0.25f / body.InverseMass;
        body.LinearVelocity = default;
    }

    private void SolveConstraints()
    {
        var contacts = CollectionsMarshal.AsSpan(constraints);
        var iterations = densePreview && contacts.Length >= 512 ? 4 : 24;
        for (var iteration = 0; iteration < iterations; iteration++)
        {
            var changed = false;
            foreach (ref var contact in contacts) changed |= contact.Solve();
            if (!changed) break;
        }
    }
    private static bool Overlaps(RigidBody a, RigidBody b) => a.Minimum.Y <= b.Maximum.Y + BoxCollision.Skin
        && b.Minimum.Y <= a.Maximum.Y + BoxCollision.Skin && a.Minimum.Z <= b.Maximum.Z + BoxCollision.Skin && b.Minimum.Z <= a.Maximum.Z + BoxCollision.Skin;
}

internal readonly record struct BodyContact(RigidBody A, RigidBody B, Vector3 Point, Vector3 Normal, float Separation);
