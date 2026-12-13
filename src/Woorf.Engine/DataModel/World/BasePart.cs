using Woorf.Engine.Datatypes;

namespace Woorf.Engine.DataModel;

/// <summary>Spatial instance with geometry, material, pivot and physics state.</summary>
public abstract partial class BasePart : Instance
{
    private readonly PivotMovement movement = new();
    private CFrame cframe = CFrame.Identity;
    private CFrame pivotOffset = CFrame.Identity;
    private Vector3 size = new(4, 1.2f, 2);
    private bool isAnchored;
    private bool locked;
    private double reflectance, transparency;
    private GuiEnum material = GuiEnum.From("Material", "Plastic");

    internal Player? NetworkOwner { get; private set; }

    /// <summary>Surface material identifier used by scripts.</summary>
    public GuiEnum Material
    {
        get => material;
        set
        {
            if (value.EnumType != "Material") throw new ArgumentException("Expected Enum.Material.");
            if (material == value) return;
            material = value;
            FirePropertyChanged(nameof(Material));
        }
    }

    /// <summary>Fraction of the part hidden from view, with one fully transparent.</summary>
    public double Transparency
    {
        get => transparency;
        set
        {
            if (!double.IsFinite(value)) throw new ArgumentException("Expected finite transparency.");
            var next = Math.Clamp(value, 0, 1);
            if (transparency == next) return;
            transparency = next;
            FirePropertyChanged(nameof(Transparency));
        }
    }

    /// <summary>Records the requested owner without transferring simulation authority.</summary>
    /// <param name="owner">Requested player, or null to clear ownership.</param>
    public void SetNetworkOwner(Player? owner) => NetworkOwner = owner;

    /// <summary>Returns the recorded owner, or null if none was assigned.</summary>
    /// <returns>The locally recorded player reference.</returns>
    public Player? GetNetworkOwner() => NetworkOwner;
    /// <summary>Requested surface reflection strength.</summary>
    public double Reflectance
    {
        get => reflectance;
        set
        {
            if (!double.IsFinite(value)) throw new ArgumentException("Expected finite reflectance.");
            var next = Math.Clamp(value, 0, 1);
            if (reflectance == next) return;
            reflectance = next;
            FirePropertyChanged(nameof(Reflectance));
        }
    }
    private readonly Dictionary<string, GuiEnum> surfaces = [];

    internal static bool IsSurfaceProperty(string property) =>
        property is "TopSurface" or "BottomSurface" or "LeftSurface" or "RightSurface" or "FrontSurface" or "BackSurface";

    internal GuiEnum GetSurface(string property) => surfaces.GetValueOrDefault(property) ?? GuiEnum.From("SurfaceType", "Smooth");
    internal void SetSurface(string property, GuiEnum value)
    {
        if (value.EnumType != "SurfaceType") throw new ArgumentException("Expected Enum.SurfaceType.");
        if (GetSurface(property) == value) return;
        surfaces[property] = value;
        FirePropertyChanged(property);
    }

    internal BasePart(string className) : base(className)
    {
        Touched = new(() => CanTouch);
        TouchEnded = new(() => CanTouch);
        GetSignal("Destroying").Connect(_ => { Touched.Close(); TouchEnded.Close(); touchingParts.Clear(); });
    }

    /// <summary>World position of the part's origin.</summary>
    public Vector3 Position
    {
        get => cframe.Position;
        set
        {
            if (Position != value) SetTransform(cframe.WithPosition(value));
        }
    }

    /// <summary>World-space transform of the part.</summary>
    public CFrame CFrame
    {
        get => cframe;
        set => SetTransform(value.Orthonormalize());
    }

    /// <summary>Local transform from the part origin to its pivot.</summary>
    public CFrame PivotOffset
    {
        get => pivotOffset;
        set
        {
            if (pivotOffset == value) return;
            pivotOffset = value;
            FirePropertyChanged("PivotOffset");
        }
    }

    /// <summary>Composes the world transform with the local pivot offset.</summary>
    /// <returns>The pivot in world coordinates.</returns>
    public CFrame GetPivot() => cframe * pivotOffset;

    /// <summary>Moves the hierarchy so this part's pivot reaches the supplied frame.</summary>
    /// <param name="target">Desired world-space pivot.</param>
    public void PivotTo(CFrame target) => movement.MoveCached(this, GetPivot(), target);

    /// <summary>Removes joints associated with this part.</summary>
    public void BreakJoints()
    {
        var root = GetAncestors().LastOrDefault() ?? this;
        foreach (var joint in root.GetDescendants().OfType<RigidJoint>()
            .Where(joint => joint.Part0 == this || joint.Part1 == this).ToArray())
            joint.Destroy();
    }

    internal void MoveToPivotTransform(CFrame value) => SetTransform(value.Orthonormalize(), false);

    private void SetTransform(CFrame value, bool shouldNotifyPosition = true)
    {
        if (cframe == value) return;
        var hasPositionChanged = cframe.Position != value.Position;
        cframe = value;
        FirePropertyChanged("CFrame");
        if (shouldNotifyPosition && hasPositionChanged) FirePropertyChanged("Position");
    }

    /// <summary>Local dimensions in studs along each axis.</summary>
    public Vector3 Size
    {
        get => size;
        set
        {
            var clamped = new Vector3(Math.Clamp(value.X, 0.001f, 2048),
                Math.Clamp(value.Y, 0.001f, 2048), Math.Clamp(value.Z, 0.001f, 2048));
            if (size == clamped) return;
            size = clamped;
            FirePropertyChanged("Size");
        }
    }

    /// <summary>Whether the part is fixed against simulated motion.</summary>
    public bool Anchored
    {
        get => isAnchored;
        set
        {
            if (isAnchored == value) return;
            isAnchored = value;
            FirePropertyChanged("Anchored");
        }
    }

    /// <summary>Editor locking flag independent of physical anchoring.</summary>
    public bool Locked
    {
        get => locked;
        set
        {
            if (locked == value) return;
            locked = value;
            FirePropertyChanged(nameof(Locked));
        }
    }

    /// <inheritdoc/>
    protected override bool HasProperty(string property) =>
        property is "Position" or "CFrame" or "PivotOffset" or "Size" or "Anchored" or "Locked" or "CanTouch" or "Color" or "BrickColor" or "Reflectance" or "Transparency" or "Material" || IsSurfaceProperty(property) || HasPhysicsProperty(property) || base.HasProperty(property);

    /// <inheritdoc/>
    protected override void CopyPropertiesTo(Instance clone)
    {
        var part = (BasePart)clone;
        part.ColorOverride = ColorOverride;
        part.cframe = cframe;
        part.pivotOffset = pivotOffset;
        part.size = size;
        part.isAnchored = isAnchored;
        part.canTouch = canTouch;
        part.locked = locked;
        part.reflectance = reflectance;
        part.transparency = transparency;
        part.material = material;
        part.NetworkOwner = NetworkOwner;
        foreach (var (name, value) in surfaces) part.surfaces.Add(name, value);
        CopyPhysicsTo(part);
    }
}
