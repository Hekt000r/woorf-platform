using Woorf.Engine.Datatypes;

namespace Woorf.Engine.DataModel;

/// <summary>Group used for player assignment and team-specific spawning.</summary>
public sealed class Team : Instance
{
    private BrickColor teamColor = new(1);
    private bool autoAssignable = true;

    internal Team() : base("Team") { }

    /// <summary>Palette color identifying the team for assignment and spawning.</summary>
    public BrickColor TeamColor
    {
        get => teamColor;
        set
        {
            if (teamColor == value) return;
            teamColor = value;
            FirePropertyChanged(nameof(TeamColor));
        }
    }

    /// <summary>Whether joining players can be assigned to this team automatically.</summary>
    public bool AutoAssignable
    {
        get => autoAssignable;
        set
        {
            if (autoAssignable == value) return;
            autoAssignable = value;
            FirePropertyChanged(nameof(AutoAssignable));
        }
    }

    /// <inheritdoc/>
    protected override bool HasProperty(string property) => property is nameof(TeamColor) or nameof(AutoAssignable) || base.HasProperty(property);

    /// <inheritdoc/>
    protected override void CopyPropertiesTo(Instance clone)
    {
        var team = (Team)clone;
        team.teamColor = teamColor;
        team.autoAssignable = autoAssignable;
    }
}
