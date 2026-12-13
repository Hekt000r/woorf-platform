using Woorf.Engine.DataModel;
using Woorf.Graphics;

namespace Woorf.Presentation;

/// <summary>Composed scene passed from the shared presentation layer to a renderer.</summary>
/// <param name="Items">World geometry including visible character poses.</param>
/// <param name="Sky">Current sky, or null to use the clear color.</param>
public sealed record WorldFrame(RenderItem[] Items, Skybox? Sky);

/// <summary>Tracks world changes for both viewers. Dispose this view to release its subscriptions.</summary>
public sealed class WorldView : IDisposable
{
    private readonly WorkspaceScene scene;
    private readonly WorkspaceSky sky;
    private readonly CharacterFrameComposer? characters;
    private readonly Player? player;
    private readonly NpcFrameComposer npcs;

    /// <summary>Subscribes to scene changes for the lifetime of this view.</summary>
    /// <param name="game">Graph to observe, typically the local client replica.</param>
    /// <param name="player">View owner, or null for a scene without a local avatar.</param>
    public WorldView(DataModel game, Player? player)
    {
        this.player = player;
        npcs=new(game);
        scene = new(game.Workspace); sky = new(game);
        if (player is not null) characters = new(player);
    }

    /// <summary>Composes scene geometry, character poses and the active sky.</summary>
    /// <param name="now">Elapsed seconds on the session clock.</param>
    /// <param name="isFirstPerson">Whether to omit the local character from the view.</param>
    /// <returns>Scene data for the current frame.</returns>
    public WorldFrame Capture(double now, bool isFirstPerson = false)
    {
        scene.SetHiddenPart(player?.Character?.PrimaryPart as Part);
        scene.SetHiddenCharacter(isFirstPerson ? player?.Character : null);
        var items = scene.Capture();
        return new(npcs.Capture(isFirstPerson ? items : characters?.Capture(items, now) ?? items,now), sky.Capture());
    }

    /// <summary>Detaches world, sky and character observers.</summary>
    public void Dispose() { characters?.Dispose(); npcs.Dispose(); sky.Dispose(); scene.Dispose(); }
}
