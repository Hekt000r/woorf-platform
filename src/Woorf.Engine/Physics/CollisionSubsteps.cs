using Woorf.Engine.DataModel;
using Woorf.Engine.Datatypes;

namespace Woorf.Engine.Physics;

internal static class CollisionSubsteps
{
    internal static int Calculate(IReadOnlyList<RigidBody> bodies, float gravity, float step, bool hasStaticBounds = false,
        PhysicsBodyOrder? sweptOrder = null, StaticColliderIndex? statics = null,
        List<RigidBody>? nearby = null, HashSet<RigidBody>? added = null)
    {
        var gravityTravel = MathF.Abs(gravity * step * step);
        nearby?.Clear();
        added?.Clear();
        foreach (var body in bodies)
        {
            body.Motion.NeedsSubsteps = false;
            if (!hasStaticBounds || !body.IsAnchored) body.UpdateBounds();
            if (body.CanTouch || body.CanCollide) UpdateSweptBounds(body, gravityTravel, step);
            if (statics == null || !(body.CanTouch || body.CanCollide)) continue;
            nearby!.Add(body);
            // Invert the fixed collider's gravitational padding for the tree query.
            var min = new Vector3(MathF.BitDecrement(body.SweptMinimumX - gravityTravel),
                MathF.BitDecrement(body.SweptMinimumY - 2 * gravityTravel), MathF.BitDecrement(body.SweptMinimumZ - gravityTravel));
            var max = new Vector3(MathF.BitIncrement(body.SweptMaximumX + gravityTravel),
                MathF.BitIncrement(body.SweptMaximumY + 2 * gravityTravel), MathF.BitIncrement(body.SweptMaximumZ + gravityTravel));
            statics.AddCandidates(body, min, max, added!, nearby);
        }
        if (statics != null)
        {
            foreach (var fixedBody in added!) UpdateSweptBounds(fixedBody, gravityTravel, step);
            bodies = nearby!;
        }
        sweptOrder ??= new(static body => body.CanTouch || body.CanCollide, swept: true);
        var candidates = sweptOrder.Sort(bodies);
        var subdivisions = 1;
        var nextDynamic = sweptOrder.FindNextDynamic(candidates);
        for (var index = 0; index < candidates.Length; index++)
        {
            var a = candidates[index];
            for (var other = a.IsAnchored ? nextDynamic[index + 1] : index + 1; other < candidates.Length && candidates[other].SweptMinimumX <= a.SweptMaximumX + BoxCollision.Skin; other = a.IsAnchored ? nextDynamic[other + 1] : other + 1)
            {
                var b = candidates[other];
                if (a.Motion == b.Motion || a.IsAnchored && b.IsAnchored) continue;
                if (!(a.CanCollide && b.CanCollide || a.CanTouch && b.CanTouch)) continue;
                if (a.SweptMinimumY > b.SweptMaximumY + BoxCollision.Skin || b.SweptMinimumY > a.SweptMaximumY + BoxCollision.Skin ||
                    a.SweptMinimumZ > b.SweptMaximumZ + BoxCollision.Skin || b.SweptMinimumZ > a.SweptMaximumZ + BoxCollision.Skin) continue;
                var first = a.IsAnchored ? b : a;
                b = a.IsAnchored ? a : b;
                var relative = first.LinearVelocity - (b.IsAnchored ? default : b.LinearVelocity);
                var acceleration = b.IsAnchored ? new Vector3(0, -gravity * step * step, 0) : default;
                var angular = first.AngularStepTravel + b.AngularStepTravel;
                if (!MayIntersect(first, b, relative * step + acceleration, angular + (b.IsAnchored ? gravityTravel : 0))) continue;
                var minimum = MinimumSize(first);
                if (!b.IsAnchored) minimum = MathF.Min(minimum, MinimumSize(b));
                var required = MathF.Ceiling((relative.Magnitude * step + (b.IsAnchored ? gravityTravel : 0) + angular) / MathF.Max(minimum * 0.25f, 0.00025f));
                if (required <= 1) continue;
                first.Motion.NeedsSubsteps = true;
                if (!b.IsAnchored) b.Motion.NeedsSubsteps = true;
                subdivisions = Math.Max(subdivisions, (int)Math.Clamp(required, 1, 64));
            }
        }
        return subdivisions;
    }

    private static void UpdateSweptBounds(RigidBody body, float gravityTravel, float step)
    {
        var travel = body.IsAnchored ? default : body.LinearVelocity * step;
        body.AngularStepTravel = AngularTravel(body, step);
        // A spinning box stays inside its circumscribed sphere regardless of how
        // many turns it makes. Retain full arc travel for the sampling rate.
        var padding = body.AngularStepTravel + (body.IsAnchored ? gravityTravel : 0);
        if (body.AngularStepTravel > 0 && body.Compound is not { Active: true })
            padding = MathF.Min(padding, body.Size.Magnitude * 0.5f);
        // A fixed collider also needs room for the gravitational displacement in the relative sweep.
        var verticalPadding = padding + (body.IsAnchored ? gravityTravel : 0);
        body.SweptMinimumY = MathF.BitDecrement(body.Minimum.Y + MathF.Min(0, travel.Y) - verticalPadding);
        body.SweptMaximumY = MathF.BitIncrement(body.Maximum.Y + MathF.Max(0, travel.Y) + verticalPadding);
        body.SweptMinimumZ = MathF.BitDecrement(body.Minimum.Z + MathF.Min(0, travel.Z) - padding);
        body.SweptMaximumZ = MathF.BitIncrement(body.Maximum.Z + MathF.Max(0, travel.Z) + padding);
        body.SweptMinimumX = body.Minimum.X + MathF.Min(0, travel.X) - padding;
        body.SweptMaximumX = body.Maximum.X + MathF.Max(0, travel.X) + padding;
    }

    private static float MinimumSize(RigidBody body) => MathF.Min(body.Size.X, MathF.Min(body.Size.Y, body.Size.Z));
    private static float AngularTravel(RigidBody body, float step)
    {
        if (body.IsAnchored || body.IsRotationLocked) return 0;
        var angle = body.AngularVelocity.Magnitude * step;
        var travel = body.Shape == PartType.Ball ? 0 : angle * body.Size.Magnitude * 0.5f;
        // The linear sweep starts tangent to the member's orbit around the center of mass.
        if (body.Compound is { Active: true })
            travel += 0.5f * angle * angle * body.MemberOffset.Position.Magnitude;
        return travel;
    }

    private static bool MayIntersect(RigidBody a, RigidBody b, Vector3 travel, float angular)
    {
        var padding = angular + BoxCollision.Skin;
        return a.Minimum.X + MathF.Min(0, travel.X) <= b.Maximum.X + padding
            && a.Maximum.X + MathF.Max(0, travel.X) >= b.Minimum.X - padding
            && a.Minimum.Y + MathF.Min(0, travel.Y) <= b.Maximum.Y + padding
            && a.Maximum.Y + MathF.Max(0, travel.Y) >= b.Minimum.Y - padding
            && a.Minimum.Z + MathF.Min(0, travel.Z) <= b.Maximum.Z + padding
            && a.Maximum.Z + MathF.Max(0, travel.Z) >= b.Minimum.Z - padding;
    }

}
