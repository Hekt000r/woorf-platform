using Woorf.Engine.Events;

namespace Woorf.Engine.DataModel;

/// <summary>Character health, movement requests and equipment state shared by players and NPCs.</summary>
public sealed partial class Humanoid : Instance
{
    private bool autoRotate = true;
    internal Datatypes.Vector3 CameraHeading { get; set; }

    /// <summary>Whether the controller may turn the character automatically.</summary>
    public bool AutoRotate
    {
        get => autoRotate;
        set
        {
            if (autoRotate == value) return;
            autoRotate = value;
            FirePropertyChanged(nameof(AutoRotate));
        }
    }

    private double health = 100;
    private double maxHealth = 100;
    internal Humanoid() : base("Humanoid") => GetSignal("Destroying").Connect(_ => { Died.Close(); HealthChanged.Close(); Jumping.Close(); });
    /// <summary>Fires once per transition from positive health to zero.</summary>
    public ScriptSignal Died { get; } = new();
    /// <summary>Fires with the clamped health before any death notification.</summary>
    public ScriptSignal HealthChanged { get; } = new();
    /// <summary>Reports changes in the character's jump state.</summary>
    public ScriptSignal Jumping { get; } = new();
    /// <summary>Nonnegative health ceiling. Reducing it also clamps current health.</summary>
    public double MaxHealth
    {
        get => maxHealth;
        set { Validate(value); if (value < 0) throw new InvalidOperationException("MaxHealth must be nonnegative."); maxHealth = value; FirePropertyChanged("MaxHealth"); Health = health; }
    }
    /// <summary>Health clamped between zero and the current maximum.</summary>
    public double Health
    {
        get => health;
        set
        {
            Validate(value);
            var next = Math.Clamp(value, 0, maxHealth);
            if (next == health) return;
            var previous = health;
            health = next;
            FirePropertyChanged("Health");
            HealthChanged.Fire(health);
            if (previous > 0 && health == 0) Died.Fire();
        }
    }
    /// <summary>Subtracts damage unless a force field protects the character.</summary>
    /// <param name="damage">Finite amount to subtract from health.</param>
    public void TakeDamage(double damage)
    {
        Validate(damage);
        if (!HasForceField()) Health -= damage;
    }

    internal bool HasForceField()
    {
        if (Parent is { } parent)
        {
            if (parent.GetChildren().Any(child => child is ForceField)) return true;
            var root = parent.FindFirstChild("HumanoidRootPart") as BasePart;
            if (root?.GetChildren().Any(child => child is ForceField) == true) return true;
        }
        return GetAncestors().Skip(1).Any(ancestor => ancestor is not Workspace &&
            ancestor.GetChildren().Any(child => child is ForceField));
    }
    private static void Validate(double value) { if (!double.IsFinite(value)) throw new InvalidOperationException("Expected finite health value."); }
    /// <inheritdoc/>
    protected override bool HasProperty(string property) => property is "Health" or "MaxHealth" or "WalkSpeed" or "JumpPower" or "MoveDirection" or "Jump" or "Jumping" or "AutoRotate" || base.HasProperty(property);
    /// <inheritdoc/>
    protected override void CopyPropertiesTo(Instance clone)
    {
        var humanoid = (Humanoid)clone;
        humanoid.health = health; humanoid.maxHealth = maxHealth;
        humanoid.autoRotate = autoRotate;
        humanoid.walkSpeed = walkSpeed; humanoid.jumpPower = jumpPower;
    }
}
