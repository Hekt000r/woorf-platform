using Woorf.Engine.Events;

namespace Woorf.Engine.DataModel;

/// <summary>Service tracking players in one endpoint's game graph.</summary>
public sealed class Players : Instance
{
    internal Players() : base("Players")
    {
        GetSignal("ChildAdded").Connect(arguments =>
        {
            if (arguments[0] is Player player) PlayerAdded.Fire(player);
        });
        GetSignal("Destroying").Connect(_ => { PlayerAdded.Close(); PlayerRemoving.Close(); });
    }

    /// <summary>Client identity for this graph, or null on the server.</summary>
    public Player? LocalPlayer { get; internal set; }
    /// <summary>Notifies listeners before the host removes a player.</summary>
    public ScriptSignal PlayerRemoving { get; } = new();
    /// <summary>Fires when a player becomes a child of this service.</summary>
    public ScriptSignal PlayerAdded { get; } = new();
    private bool shouldAutoLoadCharacters;
    private double respawnTime = 3;
    /// <summary>Enables automatic character spawning and respawning.</summary>
    public bool CharacterAutoLoads
    {
        get => shouldAutoLoadCharacters;
        set { if (shouldAutoLoadCharacters == value) return; shouldAutoLoadCharacters = value; FirePropertyChanged("CharacterAutoLoads"); }
    }
    /// <summary>Nonnegative delay in seconds before automatic respawn.</summary>
    public double RespawnTime
    {
        get => respawnTime;
        set
        {
            if (!double.IsFinite(value) || value < 0) throw new ArgumentOutOfRangeException(nameof(value));
            if (respawnTime == value) return;
            respawnTime = value; FirePropertyChanged("RespawnTime");
        }
    }
    /// <summary>Returns a snapshot of current player children in hierarchy order.</summary>
    /// <returns>Players present when the call began.</returns>
    public IReadOnlyList<Player> GetPlayers() => GetChildren().OfType<Player>().ToArray();
    /// <summary>Finds the owner of an exact character model, or null if unowned.</summary>
    /// <param name="character">Character model to match by identity.</param>
    /// <returns>Its owning player, or null.</returns>
    public Player? GetPlayerFromCharacter(Instance character) => GetPlayers().FirstOrDefault(player => player.Character == character);

    internal void Join(Player player)
    {
        if (player.Team is null && Parent is DataModel game && game.FindService("Teams") is { } teams)
        {
            var membership = GetPlayers().ToLookup(member => member.Team);
            player.Team = teams.GetChildren().OfType<Team>()
                .Where(team => team.AutoAssignable)
                .MinBy(team => membership[team].Count());
        }
        player.Parent = this;
    }

    /// <inheritdoc/>
    protected override bool HasProperty(string property) => property is "LocalPlayer" or "CharacterAutoLoads" or "RespawnTime" || base.HasProperty(property);
}
