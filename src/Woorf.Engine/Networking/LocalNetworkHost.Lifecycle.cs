using Woorf.Engine.DataModel;

namespace Woorf.Engine.Networking;

public sealed partial class LocalNetworkHost
{
    /// <summary>Starts server scripts exactly once before accepting local players.</summary>
    /// <returns>Server script startup status, zero on success.</returns>
    /// <exception cref="InvalidOperationException">The server was already started.</exception>
    public int Start()
    {
        ObjectDisposedException.ThrowIf(isDisposed, this);
        if (isStarted) throw new InvalidOperationException("Host already started.");
        isStarted = true;
        server = new RuntimeEndpoint(project.Game, this, clock);
        endpoints.Add(server);
        return server.Session.StartScripts(project.Scripts);
    }

    /// <summary>Joins a player and starts a separate client graph, rolling back the join on failure.</summary>
    /// <returns>The server-side player associated with the new client.</returns>
    public Player ConnectClient()
    {
        EnsureStarted();
        var player = CreatePlayer();
        ((Players)project.Game.GetService("Players")).Join(player);
        try
        {
            foreach (var endpoint in endpoints.Where(endpoint => endpoint.IsClient).ToArray())
                endpoint.Replicas!.Synchronize();
            if (StartClient(player) != 0) throw new InvalidOperationException("Client startup failed.");
            return player;
        }
        catch
        {
            RemoveClient(player, endpoints.FirstOrDefault(endpoint => endpoint.ServerPlayer == player));
            throw;
        }
    }

    /// <summary>Drives sessions until no scheduled work remains or a session fails.</summary>
    /// <returns>Zero on success, nonzero on failure.</returns>
    public int RunUntilIdle()
    {
        EnsureStarted();
        return Drain();
    }

    /// <summary>Removes the associated client if it is still connected.</summary>
    /// <param name="player">Server-side player returned by ConnectClient.</param>
    public void DisconnectClient(Player player)
    {
        EnsureStarted();
        var endpoint = endpoints.FirstOrDefault(endpoint => endpoint.ServerPlayer == player);
        if (endpoint is null || !endpoint.IsConnected) return;
        RemoveClient(player, endpoint);
    }

    private void RemoveClient(Player player, RuntimeEndpoint? endpoint)
    {
        if (endpoint is not null) endpoint.IsConnected = false;
        ((Players)project.Game.GetService("Players")).PlayerRemoving.Fire(player);
        foreach (var observer in endpoints.Where(item => item.IsClient && item.IsConnected).ToArray())
        {
            if (observer.Replicas!.ToClient(player) is Player replica)
                ((Players)observer.Game.GetService("Players")).PlayerRemoving.Fire(replica);
        }
        player.Destroy();
        if (endpoint is not null)
        {
            endpoints.Remove(endpoint);
            endpoint.Dispose();
        }
        foreach (var observer in endpoints.Where(item => item.IsClient).ToArray())
            observer.Replicas!.Synchronize();
    }

    void IRuntimeHost.RequestDisconnect(Player player) => disconnects.Enqueue(player);

    private void ProcessDisconnects()
    {
        while (disconnects.TryDequeue(out var player)) DisconnectClient(player);
    }

    private Player CreatePlayer()
    {
        var id = ++nextPlayerId;
        return new Player(id, $"Player{id}");
    }

    private int StartClient(Player player)
    {
        var game = new DataModel.DataModel { Name = project.Game.Name, DataDirectory = project.Game.DataDirectory };
        var endpoint = new RuntimeEndpoint(game, this, clock, player);
        endpoints.Add(endpoint);
        endpoint.Replicas = new ReplicaMap(project.Game, game);
        endpoint.Replicas.Synchronize();
        ((Players)game.GetService("Players")).LocalPlayer = (Player)endpoint.Replicas.ToClient(player)!;
        return ClientStartup.Run(endpoint, project.Game);
    }

    private void EnsureStarted()
    {
        ObjectDisposedException.ThrowIf(isDisposed, this);
        if (!isStarted) throw new InvalidOperationException("Host has not started.");
    }
}
