using Woorf.Engine.Datatypes;

namespace Woorf.Engine.DataModel;

/// <summary>Part that defines a potential respawn point and its team restrictions.</summary>
public sealed class SpawnLocation : Part
{
    private BrickColor teamColor = new(194);
    private bool isNeutral = true;
    private bool isEnabled = true;
    private int duration = 10;

    internal SpawnLocation() : base("SpawnLocation") { }

    /// <summary>Team color used when spawning is restricted.</summary>
    public BrickColor TeamColor
    {
        get => teamColor;
        set { if (teamColor == value) return; teamColor = value; FirePropertyChanged(nameof(TeamColor)); }
    }

    /// <summary>Whether players of any team may spawn here.</summary>
    public bool Neutral
    {
        get => isNeutral;
        set { if (isNeutral == value) return; isNeutral = value; FirePropertyChanged(nameof(Neutral)); }
    }

    /// <summary>Whether this pad participates in spawn selection.</summary>
    public bool Enabled
    {
        get => isEnabled;
        set { if (isEnabled == value) return; isEnabled = value; FirePropertyChanged(nameof(Enabled)); }
    }

    /// <summary>Spawn protection duration in seconds.</summary>
    public int Duration
    {
        get => duration;
        set { if (duration == value) return; duration = value; FirePropertyChanged(nameof(Duration)); }
    }

    /// <inheritdoc/>
    protected override bool HasProperty(string property) =>
        property is nameof(TeamColor) or nameof(Neutral) or nameof(Enabled) or nameof(Duration) || base.HasProperty(property);

    /// <inheritdoc/>
    protected override void CopyPropertiesTo(Instance clone)
    {
        base.CopyPropertiesTo(clone);
        var spawn = (SpawnLocation)clone;
        spawn.teamColor = teamColor;
        spawn.isNeutral = isNeutral;
        spawn.isEnabled = isEnabled;
        spawn.duration = duration;
    }
}
