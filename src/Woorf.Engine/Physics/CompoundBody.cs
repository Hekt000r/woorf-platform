using Woorf.Engine.DataModel;
using Woorf.Engine.Datatypes;
using Matrix = System.Numerics.Matrix4x4;
using NumericVector = System.Numerics.Vector3;

namespace Woorf.Engine.Physics;

// Member shapes collide individually. Impulses are resolved at the common center of mass.
internal sealed class CompoundBody
{
    internal readonly List<RigidBody> Members = [];
    internal readonly RigidBody Motion = new(-1);
    internal bool Active { get; private set; }
    internal float InverseMass { get; private set; }
    private Matrix inverseTensor;
    internal Vector3? RequestedLinearVelocity, RequestedAngularVelocity;

    internal void BeginStep()
    {
        Active = Members.Count > 1 && !Members.Exists(static member => member.IsRotationLocked);
        if (!Active) return;

        var origin = Members[0].Frame.Position;
        float mass = 0;
        Vector3 center = default, linearMomentum = default;
        foreach (var member in Members)
        {
            var m = 1 / member.InverseMass;
            mass += m;
            center += (member.Frame.Position - origin) * m;
            linearMomentum += member.LinearVelocity * m;
        }
        InverseMass = 1 / mass;
        center = origin + center * InverseMass;
        Motion.Frame = new(center);
        Motion.Aggregate = this;
        Motion.LinearVelocity = linearMomentum * InverseMass;

        Vector3 x = default, y = default, z = default, momentum = default;
        foreach (var member in Members)
        {
            var r = member.Frame.Position - center;
            member.MemberOffset = member.Frame.WithPosition(r);
            var m = 1 / member.InverseMass;
            var size = member.Size;
            var principal = member.Shape == PartType.Ball
                ? new Vector3(1, 1, 1) * (0.4f * m * member.Radius * member.Radius)
                : new Vector3(size.Y * size.Y + size.Z * size.Z, size.X * size.X + size.Z * size.Z,
                    size.X * size.X + size.Y * size.Y) * (m / 12);
            var ix = SpinInertia(member.Frame, principal, new(1, 0, 0));
            var iy = SpinInertia(member.Frame, principal, new(0, 1, 0));
            var iz = SpinInertia(member.Frame, principal, new(0, 0, 1));
            var spin = member.AngularVelocity;
            momentum += ix * spin.X + iy * spin.Y + iz * spin.Z + r.Cross((member.LinearVelocity - Motion.LinearVelocity) * m);
            // Parallel-axis theorem shifts the part's inertia to the assembly center.
            x += ix + new Vector3(r.Y * r.Y + r.Z * r.Z, -r.X * r.Y, -r.X * r.Z) * m;
            y += iy + new Vector3(-r.Y * r.X, r.X * r.X + r.Z * r.Z, -r.Y * r.Z) * m;
            z += iz + new Vector3(-r.Z * r.X, -r.Z * r.Y, r.X * r.X + r.Y * r.Y) * m;
        }
        var tensor = new Matrix(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, 0, 0, 0, 1);
        if (!Matrix.Invert(tensor, out inverseTensor))
        {
            Active = false;
            return;
        }
        Motion.AngularVelocity = RequestedAngularVelocity ?? InverseInertia(momentum);
        if (RequestedLinearVelocity is { } velocity) Motion.LinearVelocity = velocity;
        RequestedLinearVelocity = RequestedAngularVelocity = null;
        foreach (var member in Members) UpdateMember(member);
    }

    private static Vector3 SpinInertia(CFrame frame, Vector3 principal, Vector3 axis) =>
        frame.TransformVector(new(frame.RightVector.Dot(axis) * principal.X, frame.UpVector.Dot(axis) * principal.Y,
            frame.ZVector.Dot(axis) * principal.Z));

    internal Vector3 InverseInertia(Vector3 torque)
    {
        var frame = Motion.Frame;
        var local = new NumericVector(frame.RightVector.Dot(torque), frame.UpVector.Dot(torque), frame.ZVector.Dot(torque));
        var result = NumericVector.TransformNormal(local, inverseTensor);
        return frame.TransformVector(new(result.X, result.Y, result.Z));
    }

    internal void UpdateMember(RigidBody member)
    {
        member.Frame = Motion.Frame * member.MemberOffset;
        member.AngularVelocity = Motion.AngularVelocity;
        member.LinearVelocity = Motion.LinearVelocity + Motion.AngularVelocity.Cross(member.Frame.Position - Motion.Frame.Position);
    }
}
