using EngineVector3 = Woorf.Engine.Datatypes.Vector3;
using Vector3 = System.Numerics.Vector3;

namespace Woorf.Engine.Physics;

internal struct ContactConstraint
{
    private readonly ContactBody a, b;
    private readonly Vector3 normal, responseX, responseY, responseZ;
    private readonly float inverseMassSum;
    private readonly float restitutionVelocity, friction, normalMass;
    private int settledA, settledB;
    private bool settled;
    private float normalImpulse;
    private Vector3 frictionImpulse;

    internal ContactConstraint(RigidBody a, RigidBody b, EngineVector3 normal, EngineVector3 point, float bounceThreshold, float support = 0)
    {
        this.a = new(a.Motion, point); this.b = new(b.Motion, point); this.normal = ToNumerics(normal);
        inverseMassSum = this.a.InverseMass + this.b.InverseMass;
        responseX = this.a.PointResponse(Vector3.UnitX) + this.b.PointResponse(Vector3.UnitX);
        responseY = this.a.PointResponse(Vector3.UnitY) + this.b.PointResponse(Vector3.UnitY);
        responseZ = this.a.PointResponse(Vector3.UnitZ) + this.b.PointResponse(Vector3.UnitZ);
        normalMass = EffectiveMass(this.normal);
        normalImpulse = support;
        var velocity = RelativeVelocity();
        if (velocity == Vector3.Zero)
        {
            settled = true;
            settledA = this.a.ImpulseVersion;
            settledB = this.b.ImpulseVersion;
        }
        var speed = Vector3.Dot(velocity, this.normal);
        var elasticity = Mix(a.Material.Elasticity, a.Material.ElasticityWeight, b.Material.Elasticity, b.Material.ElasticityWeight);
        restitutionVelocity = speed < -bounceThreshold ? -elasticity * speed : 0;
        friction = Mix(a.Material.Friction, a.Material.FrictionWeight, b.Material.Friction, b.Material.FrictionWeight);
    }

    private static float Mix(float first, float firstWeight, float second, float secondWeight) => firstWeight + secondWeight > 0
        ? (first * firstWeight + second * secondWeight) / (firstWeight + secondWeight) : (first + second) * 0.5f;

    private Vector3 RelativeVelocity() => b.Velocity() - a.Velocity();
    private float EffectiveMass(Vector3 axis) => inverseMassSum
        + Vector3.Dot(axis, responseX * axis.X + responseY * axis.Y + responseZ * axis.Z);

    private void Apply(Vector3 impulse)
    {
        if (impulse == Vector3.Zero) return;
        a.Apply(-impulse);
        b.Apply(impulse);
    }

    internal bool Solve()
    {
        if (settled && settledA == a.ImpulseVersion && settledB == b.ImpulseVersion) return false;
        var changed = SolveImpulse();
        settled = !changed;
        if (settled)
        {
            settledA = a.ImpulseVersion;
            settledB = b.ImpulseVersion;
        }
        return changed;
    }

    private bool SolveImpulse()
    {
        if (normalMass <= 1e-12f) return false;
        var previous = normalImpulse;
        var velocity = RelativeVelocity();
        // Sub-skin residuals otherwise send roundoff impulses across resting piles.
        if (restitutionVelocity == 0 && velocity.LengthSquared() < 1e-8f) return false;
        var normalSpeed = Vector3.Dot(velocity, normal);
        normalImpulse = MathF.Max(0, normalImpulse + (restitutionVelocity - normalSpeed) / normalMass);
        var impulse = normal * (normalImpulse - previous);
        Apply(impulse);

        var limit = friction * normalImpulse;
        if (limit == 0 && frictionImpulse == Vector3.Zero) return normalImpulse != previous;
        if (impulse != Vector3.Zero)
        {
            velocity = RelativeVelocity();
            normalSpeed = Vector3.Dot(velocity, normal);
        }
        var tangent = velocity - normal * normalSpeed;
        var speed = tangent.Length();
        if (speed < 1e-8f) return normalImpulse != previous;
        tangent /= speed;
        var tangentMass = EffectiveMass(tangent);
        if (tangentMass <= 1e-12f) return normalImpulse != previous;
        var next = frictionImpulse - tangent * (speed / tangentMass);
        var length = next.Length();
        if (length > limit) next *= limit / length;
        var frictionChange = next - frictionImpulse;
        Apply(frictionChange);
        frictionImpulse = next;
        return normalImpulse != previous || frictionChange != Vector3.Zero;
    }

    private static Vector3 ToNumerics(EngineVector3 value) => new(value.X, value.Y, value.Z);

    private readonly struct ContactBody
    {
        private readonly RigidBody body;
        private readonly Vector3 offset, angularX, angularY, angularZ, anchoredPointVelocity;
        private readonly bool isAnchored, hasAngularResponse;
        internal float InverseMass { get; }
        internal int ImpulseVersion => body.ImpulseVersion;

        internal ContactBody(RigidBody body, EngineVector3 point)
        {
            this.body = body;
            offset = ToNumerics(point - body.Frame.Position);
            InverseMass = body.InverseMass;
            isAnchored = body.IsAnchored;
            if (isAnchored)
            {
                anchoredPointVelocity = ReadPointVelocity();
                return;
            }
            if (body.IsRotationLocked) return;
            hasAngularResponse = true;

            // The contact point and inertia stay fixed across all solver iterations.
            body.ContactInertia(out var x, out var y, out var z);
            angularX = y * offset.Z - z * offset.Y;
            angularY = z * offset.X - x * offset.Z;
            angularZ = x * offset.Y - y * offset.X;
        }

        private Vector3 AngularResponse(Vector3 impulse) =>
            angularX * impulse.X + angularY * impulse.Y + angularZ * impulse.Z;

        internal Vector3 PointResponse(Vector3 impulse) =>
            hasAngularResponse ? Vector3.Cross(AngularResponse(impulse), offset) : Vector3.Zero;

        private Vector3 ReadPointVelocity() =>
            body.Linear + Vector3.Cross(body.Angular, offset);

        internal Vector3 Velocity() => isAnchored ? anchoredPointVelocity : ReadPointVelocity();

        internal void Apply(Vector3 impulse)
        {
            if (InverseMass == 0) return;
            body.ImpulseVersion++;
            body.Linear += impulse * InverseMass;
            if (hasAngularResponse)
                body.Angular += AngularResponse(impulse);
        }
    }
}
