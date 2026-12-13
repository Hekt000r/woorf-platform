namespace Woorf.Engine.DataModel;

/// <summary>Protects a character from damage applied through Humanoid.TakeDamage.</summary>
public sealed class ForceField : Instance
{
    private bool isVisible = true;

    internal ForceField() : base("ForceField") { }

    /// <summary>Controls visual presentation independently of damage protection.</summary>
    public bool Visible
    {
        get => isVisible;
        set { if (isVisible == value) return; isVisible = value; FirePropertyChanged(nameof(Visible)); }
    }

    /// <inheritdoc/>
    protected override bool HasProperty(string property) => property == nameof(Visible) || base.HasProperty(property);
    /// <inheritdoc/>
    protected override void CopyPropertiesTo(Instance clone) => ((ForceField)clone).isVisible = isVisible;
}
