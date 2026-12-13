using Woorf.Engine.Datatypes;
using Woorf.Engine.Events;
using Woorf.Engine.Physics;

namespace Woorf.Engine.DataModel;

/// <summary>Radial effect that evaluates nearby parts in the workspace.</summary>
public sealed class Explosion : Instance
{
    private Vector3 position;
    private double blastRadius = 4, blastPressure = 500000, destroyJointRadiusPercent = 1;
    private bool isVisible = true, hasDetonated;

    internal Explosion() : base("Explosion")
    {
        GetSignal("Destroying").Connect(_ => Hit.Close());
        GetSignal("AncestryChanged").Connect(_ => DetonateInWorkspace());
    }

    /// <summary>Reports affected parts and their distances.</summary>
    public ScriptSignal Hit { get; } = new();

    private void DetonateInWorkspace()
    {
        if (hasDetonated || GetAncestors().OfType<Workspace>().FirstOrDefault() is not { } workspace) return;
        hasDetonated = true;
        var isClient = workspace.Parent is DataModel game &&
            game.FindService("RunService") is RunService { IsClientRuntime: true };
        var appliesPressure = blastPressure > 0 && !isClient;
        if (!Hit.HasConnections && !appliesPressure) return;

        var hits = new List<(BasePart Part, Vector3 Offset)>();
        var joints = new List<RigidJoint>();
        foreach (var instance in workspace.GetDescendants())
        {
            if (instance is BasePart part && IsInRange(part, blastRadius)) hits.Add((part, part.Position - position));
            else if (appliesPressure && instance is RigidJoint joint) joints.Add(joint);
        }
        foreach (var (part, offset) in hits)
            if (!part.IsDestroyed && part.IsDescendantOf(workspace)) Hit.Fire(part, (double)offset.Magnitude);
        if (!appliesPressure) return;
        if (destroyJointRadiusPercent > 0)
            BreakBlastJoints(joints, blastRadius * destroyJointRadiusPercent);
        var movableHits = hits.Where(hit => !hit.Part.Anchored && hit.Part.IsDescendantOf(workspace))
            .Select(hit => hit.Part).ToHashSet();
        if (movableHits.Count == 0) return;
        // Hit and joint-destruction callbacks may have created or rewired joints.
        if (workspace.GetDescendants().OfType<RigidJoint>().Any(joint => joint.IsActive &&
            (movableHits.Contains(joint.Part0!) || movableHits.Contains(joint.Part1!))))
        {
            var current = workspace.GetDescendants().ToArray();
            movableHits.ExceptWith(AnchoredAssemblies.FindParts(current.OfType<BasePart>().ToHashSet(), current.OfType<RigidJoint>()));
        }
        foreach (var (part, offset) in hits)
        {
            if (part.IsDestroyed || !movableHits.Contains(part) || !part.IsDescendantOf(workspace) || offset.Magnitude == 0) continue;
            ApplyImpulse(part, offset.Unit);
        }
    }

    private void ApplyImpulse(BasePart part, Vector3 direction)
    {
        var body = new RigidBody(0)
        {
            Size = part.Size,
            Frame = part.CFrame,
            Material = part.CustomPhysicalProperties ?? PhysicalProperties.Default,
            Shape = part is Part shaped ? shaped.Shape : PartType.Block
        };
        // Studio box probes in docs/brickbattle-physics fit a radial impulse
        // proportional to diagonal squared and a spin impulse along the same axis.
        var diagonalSquared = part.Size.Dot(part.Size);
        var impulse = direction * (float)(blastPressure * 0.0000548246 * diagonalSquared);
        part.AssemblyLinearVelocity += impulse * body.InverseMass;
        part.AssemblyAngularVelocity += body.InverseInertia(impulse * (MathF.Sqrt(diagonalSquared) * 0.25f));
    }

    private void BreakBlastJoints(IEnumerable<RigidJoint> joints, double radius)
    {
        foreach (var joint in joints)
        {
            if (joint.IsDestroyed || !joint.IsActive) continue;
            if (!IsInRange(joint.Part0!, radius) && !IsInRange(joint.Part1!, radius)) continue;
            var humanoid = joint.GetAncestors().OfType<Model>()
                .Select(model => model.FindFirstChild("Humanoid") as Humanoid).FirstOrDefault(found => found is not null);
            if (humanoid?.HasForceField() == true) continue;
            joint.Destroy();
            if (joint.Name == "Neck" && humanoid is not null) humanoid.Health = 0;
        }
    }

    private bool IsInRange(BasePart part, double radius)
    {
        // Studio excludes parts at or above four blast radii in diagonal length.
        if (!part.CanQuery || part.Size.Dot(part.Size) >= 16 * blastRadius * blastRadius) return false;
        var offset = position - part.Position;
        var local = new Vector3(offset.Dot(part.CFrame.RightVector), offset.Dot(part.CFrame.UpVector),
            offset.Dot(part.CFrame.ZVector));
        var half = part.Size * 0.5f;
        var distance = new Vector3(MathF.Max(0, MathF.Abs(local.X) - half.X),
            MathF.Max(0, MathF.Abs(local.Y) - half.Y), MathF.Max(0, MathF.Abs(local.Z) - half.Z));
        return distance.Dot(distance) <= radius * radius;
    }

    /// <summary>World-space origin of the blast.</summary>
    public Vector3 Position
    {
        get => position;
        set { if (position == value) return; position = value; FirePropertyChanged(nameof(Position)); }
    }

    /// <summary>Reach of the blast in studs.</summary>
    public double BlastRadius
    {
        get => blastRadius;
        set => SetNumber(ref blastRadius, value, 0, 100, nameof(BlastRadius));
    }

    /// <summary>Strength used when applying blast motion.</summary>
    public double BlastPressure
    {
        get => blastPressure;
        set => SetNumber(ref blastPressure, value, 0, float.MaxValue, nameof(BlastPressure));
    }

    /// <summary>Fraction of the radius within which joints may break.</summary>
    public double DestroyJointRadiusPercent
    {
        get => destroyJointRadiusPercent;
        set => SetNumber(ref destroyJointRadiusPercent, value, 0, 1, nameof(DestroyJointRadiusPercent));
    }

    /// <summary>Whether the visual effect is requested.</summary>
    public bool Visible
    {
        get => isVisible;
        set { if (isVisible == value) return; isVisible = value; FirePropertyChanged(nameof(Visible)); }
    }

    /// <inheritdoc/>
    protected override bool HasProperty(string property) => property is nameof(Position) or nameof(BlastRadius)
        or nameof(BlastPressure) or nameof(DestroyJointRadiusPercent) or nameof(Visible) or nameof(Hit) || base.HasProperty(property);

    /// <inheritdoc/>
    protected override void CopyPropertiesTo(Instance clone)
    {
        var explosion = (Explosion)clone;
        explosion.position = position;
        explosion.blastRadius = blastRadius;
        explosion.blastPressure = blastPressure;
        explosion.destroyJointRadiusPercent = destroyJointRadiusPercent;
        explosion.isVisible = isVisible;
    }

    private void SetNumber(ref double field, double value, double minimum, double maximum, string property)
    {
        if (!double.IsFinite(value)) throw new ArgumentException("Expected finite explosion value.");
        var next = Math.Clamp(value, minimum, maximum);
        if (field == next) return;
        field = next;
        FirePropertyChanged(property);
    }
}
