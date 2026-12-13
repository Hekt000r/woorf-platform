namespace Woorf.Engine.DataModel;

/// <summary>Session identity with team membership, camera preferences and a replaceable character.</summary>
public sealed partial class Player : Instance
{
    internal Player(int userId = 0, string name = "Player") : base("Player")
    {
        UserId = userId;
        Name = name;
        GetSignal("Destroying").Connect(_ => { Character = null; CharacterAdded.Close(); CharacterRemoving.Close(); });
    }

    private Instance? team;
    internal Dictionary<string, double> LegacyNumbers { get; } = new(StringComparer.Ordinal);
    internal Datatypes.BrickColor NeutralTeamColor { get; private set; } = new(1);

    /// <summary>Team selection color used for matching team membership.</summary>
    public Datatypes.BrickColor TeamColor
    {
        get => Team is Team current ? current.TeamColor : NeutralTeamColor;
        set
        {
            var game = GetAncestors().OfType<DataModel>().FirstOrDefault();
            var next = game?.FindService("Teams")?.GetChildren().OfType<Team>().FirstOrDefault(item => item.TeamColor == value);
            SetNeutralTeamColor(value);
            Team = next;
        }
    }

    internal void SetNeutralTeamColor(Datatypes.BrickColor color)
    {
        if (NeutralTeamColor == color) return;
        NeutralTeamColor = color;
        if (Team is null) FirePropertyChanged(nameof(TeamColor));
    }
    /// <summary>Assigned team, or null without membership.</summary>
    public Instance? Team
    {
        get => team;
        set
        {
            if (value is not null && value.ClassName != "Team") throw new InvalidOperationException("Expected Team.");
            if (team == value) return;
            team = value;
            FirePropertyChanged("Team");
            FirePropertyChanged("Neutral");
            FirePropertyChanged(nameof(TeamColor));
        }
    }
    /// <summary>Whether the player is unaffiliated for team play.</summary>
    public bool Neutral => Team is null;
    /// <summary>Numeric identity assigned by the hosting session.</summary>
    public int UserId { get; internal set; }

    private double cameraMinZoomDistance = .5;
    private double cameraMaxZoomDistance = 128;
    private Datatypes.GuiEnum cameraMode = Datatypes.GuiEnum.From("CameraMode", "Classic");

    /// <summary>Closest permitted camera distance in studs.</summary>
    public double CameraMinZoomDistance
    {
        get => cameraMinZoomDistance;
        set => SetZoomDistance(ref cameraMinZoomDistance, value, .5, cameraMaxZoomDistance, nameof(CameraMinZoomDistance));
    }

    /// <summary>Farthest permitted camera distance in studs.</summary>
    public double CameraMaxZoomDistance
    {
        get => cameraMaxZoomDistance;
        set => SetZoomDistance(ref cameraMaxZoomDistance, value, cameraMinZoomDistance, 400, nameof(CameraMaxZoomDistance));
    }

    /// <summary>Camera policy including first-person locking.</summary>
    public Datatypes.GuiEnum CameraMode
    {
        get => cameraMode;
        set
        {
            if (value.EnumType != "CameraMode") throw new ArgumentException("Expected Enum.CameraMode.");
            if (cameraMode == value) return;
            cameraMode = value;
            FirePropertyChanged(nameof(CameraMode));
        }
    }

    private void SetZoomDistance(ref double distance, double value, double min, double max, string property)
    {
        if (!double.IsFinite(value)) throw new ArgumentOutOfRangeException(nameof(value));
        var updated = Math.Clamp(value, min, max);
        if (distance == updated) return;
        distance = updated;
        FirePropertyChanged(property);
    }

    /// <inheritdoc/>
    protected override bool HasProperty(string property) => property is "UserId" or "userId" or "Team" or "TeamColor" or "Neutral" or "Character" or "CameraMinZoomDistance"
        or "CameraMaxZoomDistance" or "CameraMode" or "DataReady" || base.HasProperty(property);

    /// <inheritdoc/>
    protected override void CopyPropertiesTo(Instance clone)
    {
        var player = (Player)clone;
        player.UserId = UserId;
        player.NeutralTeamColor = NeutralTeamColor;
        player.cameraMinZoomDistance = cameraMinZoomDistance;
        player.cameraMaxZoomDistance = cameraMaxZoomDistance;
        player.cameraMode = cameraMode;
    }
}
