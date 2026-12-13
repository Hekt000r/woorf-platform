using Woorf.Engine.Datatypes;
using Woorf.Engine.Events;

namespace Woorf.Engine.DataModel;

/// <summary>Equippable instance whose parent and handle determine equipment state.</summary>
public sealed class Tool : Model
{
    private bool isActive;
    private Model? equippedCharacter;
    private bool enabled = true, requiresHandle = true, canBeDropped = true, manualActivationOnly;
    private string toolTip = "", textureId = "";
    private CFrame grip = CFrame.Identity;

    internal Tool() : base("Tool")
    {
        GetPropertyChangedSignal("Parent").Connect(_ => UpdateEquipment());
        GetSignal("ChildAdded").Connect(_ => UpdateEquipment());
        GetSignal("ChildRemoved").Connect(_ => UpdateEquipment());
        GetSignal("Destroying").Connect(_ =>
        {
            Deactivate();
            Activated.Close(); Deactivated.Close(); Equipped.Close(); Unequipped.Close();
        });
    }

    /// <summary>Allows new activations when the character is alive.</summary>
    public bool Enabled { get => enabled; set { Set(ref enabled, value, nameof(Enabled)); if (!value) Deactivate(); } }
    /// <summary>Requires a Handle part before equipment and activation.</summary>
    public bool RequiresHandle { get => requiresHandle; set { Set(ref requiresHandle, value, nameof(RequiresHandle)); UpdateEquipment(); } }
    /// <summary>Indicates whether dropping is permitted.</summary>
    public bool CanBeDropped { get => canBeDropped; set => Set(ref canBeDropped, value, nameof(CanBeDropped)); }
    /// <summary>Indicates that scripts control activation rather than automatic input.</summary>
    public bool ManualActivationOnly { get => manualActivationOnly; set => Set(ref manualActivationOnly, value, nameof(ManualActivationOnly)); }
    /// <summary>Descriptive text for inventory interfaces.</summary>
    public string ToolTip { get => toolTip; set => Set(ref toolTip, value, nameof(ToolTip)); }
    /// <summary>Image identifier for the inventory slot.</summary>
    public string TextureId { get => textureId; set => Set(ref textureId, value, nameof(TextureId)); }
    /// <summary>Transform used to align the handle with the character's hand.</summary>
    public CFrame Grip
    {
        get => grip;
        set
        {
            if (grip == value) return;
            var previous = grip;
            grip = value;
            FirePropertyChanged(nameof(Grip));
            if (previous.LookVector != value.LookVector) FirePropertyChanged(nameof(GripForward));
            if (previous.RightVector != value.RightVector) FirePropertyChanged(nameof(GripRight));
            if (previous.UpVector != value.UpVector) FirePropertyChanged(nameof(GripUp));
        }
    }

    /// <summary>Forward direction of the grip basis.</summary>
    public Vector3 GripForward
    {
        get => Grip.LookVector;
        set => Grip = new(Grip.Position, Grip.RightVector, Grip.UpVector, value * -1);
    }

    /// <summary>Right direction of the grip basis.</summary>
    public Vector3 GripRight
    {
        get => Grip.RightVector;
        set => Grip = new(Grip.Position, value, Grip.UpVector, Grip.ZVector);
    }

    /// <summary>Up direction of the grip basis.</summary>
    public Vector3 GripUp
    {
        get => Grip.UpVector;
        set => Grip = new(Grip.Position, Grip.RightVector, value, Grip.ZVector);
    }
    /// <summary>Fires on entry into the active state.</summary>
    public ScriptSignal Activated { get; } = new();
    /// <summary>Fires when an active use ends.</summary>
    public ScriptSignal Deactivated { get; } = new();
    /// <summary>Reports attachment to a character with required equipment present.</summary>
    public ScriptSignal Equipped { get; } = new();
    /// <summary>Reports removal from the previous character.</summary>
    public ScriptSignal Unequipped { get; } = new();
    internal BasePart? Handle => FindFirstChild("Handle") as BasePart;

    internal bool IsHeld => Parent is Model character && character.FindFirstChild("Humanoid") is Humanoid;

    internal void UpdateHeldParts(Part root)
    {
        if (Handle is not { } handle) return;
        var hand = root.CFrame * new CFrame(new Vector3(.85f, -.35f, -.55f));
        var target = hand * Grip.Inverse();
        if ((handle.Position - target.Position).Magnitude < .00001f && handle.CFrame.Rotation == target.Rotation) return;
        var delta = target * handle.CFrame.Inverse();
        foreach (var part in GetDescendants().OfType<BasePart>())
            part.CFrame = delta * part.CFrame;
    }

    /// <summary>Begins use if enabled, inactive, properly equipped and held by a living humanoid.</summary>
    public void Activate()
    {
        if (isActive || !Enabled || (RequiresHandle && Handle is null) ||
            Parent?.FindFirstChild("Humanoid") is not Humanoid { Health: > 0 }) return;
        isActive = true;
        Activated.Fire();
    }

    /// <summary>Ends the current use, ignoring duplicate releases.</summary>
    public void Deactivate()
    {
        if (!isActive) return;
        isActive = false;
        Deactivated.Fire();
    }

    private void UpdateEquipment()
    {
        var next = (!RequiresHandle || Handle is not null) && Parent is Model model &&
            model.FindFirstChild("Humanoid") is Humanoid ? model : null;
        if (equippedCharacter == next) return;
        var hadEquipment = equippedCharacter is not null;
        equippedCharacter = next;
        Deactivate();
        if (hadEquipment) Unequipped.Fire();
        if (next is not null) Equipped.Fire();
    }

    private void Set<T>(ref T field, T value, string property)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        FirePropertyChanged(property);
    }

    /// <inheritdoc/>
    protected override bool HasProperty(string property) => property is "Enabled" or "RequiresHandle" or "CanBeDropped"
        or "ManualActivationOnly" or "ToolTip" or "TextureId" or "Grip" or "GripForward" or "GripRight" or "GripUp" || base.HasProperty(property);

    /// <inheritdoc/>
    protected override void CopyPropertiesTo(Instance clone)
    {
        base.CopyPropertiesTo(clone);
        var tool = (Tool)clone;
        tool.enabled = enabled; tool.requiresHandle = requiresHandle; tool.canBeDropped = canBeDropped;
        tool.manualActivationOnly = manualActivationOnly; tool.toolTip = toolTip; tool.textureId = textureId; tool.grip = grip;
    }
}
