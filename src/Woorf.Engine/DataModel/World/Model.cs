using Woorf.Engine.Datatypes;
using Woorf.Engine.Events;

namespace Woorf.Engine.DataModel;

/// <summary>Spatial container supporting explicit, primary-part and automatic pivots.</summary>
public class Model : Instance
{
    private readonly PivotMovement movement = new();
    private CFrame worldPivot = CFrame.Identity;
    private bool hasWorldPivot;
    private BasePart[]? boundParts;
    private BasePart? primaryPart;
    private bool hasPrimaryBeenDescendant;
    private ScriptConnection? primaryDestroying;
    private ScriptConnection? primaryAncestry;

    internal Model(string className = "Model") : base(className)
    {
        GetSignal("Destroying").Connect(_ => DisconnectPrimaryPart());
    }

    internal bool HasAutomaticWorldPivot => !hasWorldPivot;

    /// <summary>Part whose pivot drives the model when assigned.</summary>
    public BasePart? PrimaryPart
    {
        get => primaryPart;
        set
        {
            if (primaryPart == value) return;
            DisconnectPrimaryPart();
            primaryPart = value;
            hasPrimaryBeenDescendant = value?.IsDescendantOf(this) == true;
            if (value is not null)
            {
                primaryDestroying = value.GetSignal("Destroying").Connect(_ => PrimaryPart = null);
                primaryAncestry = value.GetSignal("AncestryChanged").Connect(_ => UpdatePrimaryAncestry(value));
            }
            FirePropertyChanged("PrimaryPart");
        }
    }

    /// <summary>World-space pivot used without a primary part.</summary>
    public CFrame WorldPivot
    {
        get => hasWorldPivot ? worldPivot : CalculateInitialPivot();
        set
        {
            var previous = WorldPivot;
            worldPivot = value;
            hasWorldPivot = true;
            if (previous != value) FirePropertyChanged("WorldPivot");
        }
    }

    /// <summary>Resolves the effective pivot including primary-part and automatic behavior.</summary>
    /// <returns>The resolved world-space frame.</returns>
    public CFrame GetPivot() => PrimaryPart?.GetPivot() ?? WorldPivot;
    /// <summary>Moves descendant parts while preserving their relative placement.</summary>
    /// <param name="target">Desired world-space pivot.</param>
    public void PivotTo(CFrame target) => movement.MoveCached(this, GetPivot(), target);

    internal void MoveTo(Vector3 position)
    {
        var reference = PrimaryPart ?? GetDescendants().OfType<BasePart>().FirstOrDefault();
        if (reference is null) return;
        PivotTo(new CFrame(position) * reference.CFrame.Inverse() * GetPivot());
    }
    /// <summary>Returns the oriented bounds frame and dimensions of the model's parts.</summary>
    /// <returns>Center frame and dimensions in studs.</returns>
    public (CFrame Frame, Vector3 Size) GetBoundingBox() =>
        PartBounds.Calculate(GetDescendants().OfType<BasePart>(), GetPivot());
    /// <summary>Returns only the dimensions of the model bounds.</summary>
    /// <returns>Local spans of the oriented bounds in studs.</returns>
    public Vector3 GetExtentsSize() => GetBoundingBox().Size;

    // Legacy scripts call MakeJoints after moving geometry. Imported welds are already
    // explicit and the solver does not synthesize surface joints, so this is accepted as a no-op.
    /// <summary>Accepts legacy calls without creating automatic joints.</summary>
    public void MakeJoints() { }

    /// <summary>Breaks rigid connections associated with the model.</summary>
    public void BreakJoints()
    {
        foreach (var joint in GetDescendants().OfType<RigidJoint>().ToArray()) joint.Destroy();
    }

    private void DisconnectPrimaryPart()
    {
        primaryDestroying?.Disconnect();
        primaryAncestry?.Disconnect();
        primaryDestroying = null;
        primaryAncestry = null;
    }

    private void UpdatePrimaryAncestry(BasePart part)
    {
        if (part.IsDescendantOf(this)) hasPrimaryBeenDescendant = true;
        else if (hasPrimaryBeenDescendant) PrimaryPart = null;
    }

    private CFrame CalculateInitialPivot()
    {
        if (boundParts == null)
        {
            boundParts = GetDescendants().OfType<BasePart>().ToArray();
            DescendantMutated += InvalidateBoundParts;
        }
        return PartBounds.CalculateWorldCenter(boundParts);
    }

    private void InvalidateBoundParts(Instance instance, string property)
    {
        if (property != "Parent") return;
        boundParts = null;
        DescendantMutated -= InvalidateBoundParts;
    }

    /// <inheritdoc/>
    protected override bool HasProperty(string property) =>
        property is "PrimaryPart" or "WorldPivot" || base.HasProperty(property);

    /// <inheritdoc/>
    protected override void CopyPropertiesTo(Instance clone)
    {
        var model = (Model)clone;
        model.worldPivot = worldPivot;
        model.hasWorldPivot = hasWorldPivot;
    }

    /// <inheritdoc/>
    protected override void ResolveCloneReferences(Instance clone, IReadOnlyDictionary<Instance, Instance> clones)
    {
        if (primaryPart is not null)
            ((Model)clone).PrimaryPart = clones.TryGetValue(primaryPart, out var copied) ? (BasePart)copied : primaryPart;
    }
}
