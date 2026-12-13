using Woorf.Engine.Datatypes;
using Woorf.Engine.DataModel;

namespace Woorf.Engine.Physics;

internal sealed class RigidBody(int id)
{
    internal int Id { get; } = id;
    internal int ImpulseVersion, ContactCount, VerticalContacts;
    internal float SupportImpulse;
    internal CompoundBody? Compound;
    internal CFrame MemberOffset;
    internal CompoundBody? Aggregate;
    internal RigidBody Motion => Compound is { Active: true } assembly ? assembly.Motion : this;
    internal Vector3 CorrectionOrigin;
    private bool hasContactInertia;
    private System.Numerics.Vector3 inertiaX, inertiaY, inertiaZ;

    internal void ContactInertia(out System.Numerics.Vector3 x, out System.Numerics.Vector3 y, out System.Numerics.Vector3 z)
    {
        if (!hasContactInertia)
        {
            inertiaX = ToNumerics(InverseInertia(new(1, 0, 0)));
            inertiaY = ToNumerics(InverseInertia(new(0, 1, 0)));
            inertiaZ = ToNumerics(InverseInertia(new(0, 0, 1)));
            hasContactInertia = true;
        }
        x = inertiaX;
        y = inertiaY;
        z = inertiaZ;
    }

    private static System.Numerics.Vector3 ToNumerics(Vector3 v) => new(v.X, v.Y, v.Z);
    internal CFrame Frame;
    internal CFrame CharacterRotation;
    internal System.Numerics.Vector3 Linear, Angular;
    internal Vector3 Size;
    internal Vector3 LinearVelocity
    {
        get => new(Linear.X, Linear.Y, Linear.Z);
        set => Linear = new(value.X, value.Y, value.Z);
    }
    internal Vector3 AngularVelocity
    {
        get => new(Angular.X, Angular.Y, Angular.Z);
        set => Angular = new(value.X, value.Y, value.Z);
    }
    internal PhysicalProperties Material;
    internal bool IsAnchored, CanCollide;
    internal bool CanTouch = true;
    internal bool IsRotationLocked;
    internal CFrame PublishedFrame => IsRotationLocked ? CharacterRotation.WithPosition(Frame.Position) : Frame;
    internal PartType Shape = PartType.Block;
    internal float Radius => MathF.Min(Size.X, MathF.Min(Size.Y, Size.Z)) * 0.5f;
    internal float Volume => Shape == PartType.Ball ? 4f / 3 * MathF.PI * Radius * Radius * Radius : Size.X * Size.Y * Size.Z;
    internal Vector3 Minimum, Maximum;
    internal float SweptMinimumX, SweptMaximumX, SweptMinimumY, SweptMaximumY, SweptMinimumZ, SweptMaximumZ;
    internal float AngularStepTravel;
    internal bool NeedsSubsteps;
    internal float InverseMass => Aggregate != null ? Aggregate.InverseMass : IsAnchored ? 0 : 1 / MathF.Max(1e-9f, Volume * Material.Density);
    internal Vector3 Axis(int index) => index switch { 0 => Frame.RightVector, 1 => Frame.UpVector, _ => Frame.ZVector };
    internal float Half(int index) => (index switch { 0 => Size.X, 1 => Size.Y, _ => Size.Z }) * 0.5f;
    internal Vector3 InverseInertia(Vector3 torque)
    {
        if (Aggregate != null) return Aggregate.InverseInertia(torque);
        if (IsAnchored || IsRotationLocked) return default;
        if (Shape == PartType.Ball) return torque * (2.5f * InverseMass / (Radius * Radius));
        var scale = 12 * InverseMass;
        var local = new Vector3(torque.Dot(Axis(0)) * scale / (Size.Y * Size.Y + Size.Z * Size.Z),
            torque.Dot(Axis(1)) * scale / (Size.X * Size.X + Size.Z * Size.Z),
            torque.Dot(Axis(2)) * scale / (Size.X * Size.X + Size.Y * Size.Y));
        return Frame.TransformVector(local);
    }
    internal void Integrate(float gravity, float step)
    {
        hasContactInertia = false;
        if (IsRotationLocked) AngularVelocity = default;
        if (IsAnchored) return;
        LinearVelocity += new Vector3(0, -gravity * step, 0);
        Frame = Frame.WithPosition(Frame.Position + LinearVelocity * step);
        var speed = AngularVelocity.Magnitude;
        if (speed > 1e-7f)
            Frame = (CFrame.FromAxisAngle(AngularVelocity / speed, speed * step) * Frame.Rotation)
                .WithPosition(Frame.Position).Orthonormalize();
    }
    internal void UpdateBounds()
    {
        var right = Axis(0); var up = Axis(1); var back = Axis(2);
        var extent = new Vector3(MathF.Abs(right.X) * Half(0) + MathF.Abs(up.X) * Half(1) + MathF.Abs(back.X) * Half(2),
            MathF.Abs(right.Y) * Half(0) + MathF.Abs(up.Y) * Half(1) + MathF.Abs(back.Y) * Half(2),
            MathF.Abs(right.Z) * Half(0) + MathF.Abs(up.Z) * Half(1) + MathF.Abs(back.Z) * Half(2));
        Minimum = Frame.Position - extent; Maximum = Frame.Position + extent;
        if (Shape == PartType.Ball)
        {
            var radius = new Vector3(Radius, Radius, Radius);
            Minimum = Frame.Position - radius; Maximum = Frame.Position + radius;
        }
    }
}
