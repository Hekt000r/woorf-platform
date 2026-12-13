using Woorf.Engine.DataModel;
using Woorf.Engine.Datatypes;
using Woorf.Engine.Networking;

internal static class PointerSceneRegressionTests
{
    internal static int Run() =>
        Check("Mouse.Hit returns the nearest surface along the view ray", CheckMouseHit) +
        Check("Mouse.Hit follows an off-center pointer", CheckOffCenterHit) +
        Check("scene capture hides and restores parts when transparency changes", CheckSceneTransparency) +
        Check("part transparency reaches the browser draw packet", CheckPartialTransparency) +
        Check("server transparency changes reach the local client scene", CheckLocalTransparencyReplication) +
        Check("server transparency changes reach the wire client scene", CheckWireTransparencyReplication);

    private static void CheckMouseHit()
    {
        var game = new DataModel();
        ((RunService)game.GetService("RunService")).IsClientRuntime = true;
        var player = (Player)Instance.Create("Player");
        player.Parent = game.GetService("Players");
        AddTarget(game.Workspace, new(0, 0, -20));
        AddTarget(game.Workspace, new(0, 0, -10));
        var hit = player.GetMouse().Hit.Position;
        if ((hit - new Vector3(0, 0, -9)).Magnitude > 0.001f)
            throw new Exception($"Expected nearest front surface at (0, 0, -9), got {hit}.");
    }

    private static void CheckOffCenterHit()
    {
        var game = new DataModel();
        ((RunService)game.GetService("RunService")).IsClientRuntime = true;
        var player = (Player)Instance.Create("Player");
        player.Parent = game.GetService("Players");
        var camera = ((Workspace)game.Workspace).CurrentCamera!;
        camera.Resize(200, 100);
        camera.FieldOfView = 90;
        AddTarget(game.Workspace, new(9, 0, -10));
        var mouse = player.GetMouse();
        mouse.SetPointer(50, 50);
        var sky = mouse.Hit;
        var ray = new Vector3(-1, 0, -1).Unit;
        if ((sky.Position - ray * 10000).Magnitude > 0.1f || (sky.LookVector - ray).Magnitude > .001f)
            throw new Exception("Sky aim must extend along the cursor ray with matching orientation.");
        mouse.SetPointer(150, 50);
        var hit = mouse.Hit.Position;
        if ((hit - new Vector3(9, 0, -9)).Magnitude > 0.001f)
            throw new Exception($"Expected off-center front surface at (9, 0, -9), got {hit}.");
    }

    private static void CheckSceneTransparency()
    {
        var workspace = new DataModel().Workspace;
        var part = AddTarget(workspace, new(0, 0, -10));
        using var scene = new WorkspaceScene(workspace);
        if (scene.Capture().Length != 1) throw new Exception("Expected a visible part initially.");
        part.Transparency = 1;
        if (scene.Capture().Length != 0) throw new Exception("Fully transparent part remained in the scene.");
        part.Transparency = 0;
        if (scene.Capture().Length != 1) throw new Exception("Opaque part did not return to the scene.");
    }

    private static void CheckPartialTransparency()
    {
        var workspace = new DataModel().Workspace;
        var part = AddTarget(workspace, new(0, 0, -10));
        using var scene = new WorkspaceScene(workspace);
        scene.Capture();
        part.Transparency = 0.25;
        var packet = new ScenePacketEncoder().Encode(new(scene.Capture(), null), new Woorf.Graphics.PerspectiveCamera(), 1);
        var json = System.Text.Json.JsonSerializer.SerializeToElement(packet);
        if (!json.TryGetProperty("transparent", out var transparent) || transparent.GetArrayLength() != 1
            || transparent[0].GetProperty("opacity").GetSingle() != 0.75f
            || json.GetProperty("batches")[0].GetProperty("count").GetInt32() != 0)
            throw new Exception("Expected the part in the transparent pass with opacity 0.75.");
    }

    private static void CheckLocalTransparencyReplication()
    {
        var server = new DataModel();
        var client = new DataModel();
        var part = AddTarget(server.Workspace, new(0, 0, -10));
        using var map = new ReplicaMap(server, client);
        map.Synchronize();
        CheckReplicatedVisibility(part, client.Workspace, () => map.Synchronize());
    }

    private static void CheckWireTransparencyReplication()
    {
        var server = new DataModel();
        var client = new DataModel();
        var part = AddTarget(server.Workspace, new(0, 0, -10));
        using var authority = new WireGraph(server, true);
        using var receiver = new WireGraph(client, false);
        var baseline = new ReplicationBaseline();
        var updates = new ReplicaUpdates(receiver);
        var snapshot = authority.Capture();
        baseline.Initialize(snapshot);
        updates.Initialize(snapshot);
        CheckReplicatedVisibility(part, client.Workspace, () =>
        {
            if (baseline.BuildDelta(authority.Capture(), []) is { } delta) updates.Apply(delta);
        });
    }

    private static void CheckReplicatedVisibility(Part serverPart, Instance clientWorkspace, Action synchronize)
    {
        using var scene = new WorkspaceScene(clientWorkspace);
        if (scene.Capture().Length != 1) throw new Exception("Expected the replicated part to start visible.");
        serverPart.Transparency = 1;
        synchronize();
        if (scene.Capture().Length != 0) throw new Exception("Server transparency change did not hide the client part.");
        serverPart.Transparency = 0.25;
        synchronize();
        if (scene.Capture() is not [{ Opacity: 0.75f }])
            throw new Exception("Server transparency change did not restore the client part with partial opacity.");
    }

    private static Part AddTarget(Instance workspace, Vector3 position)
    {
        var part = (Part)Instance.Create("Part");
        part.Size = new(2, 2, 2);
        part.Position = position;
        part.Parent = workspace;
        return part;
    }

    private static int Check(string name, Action check)
    {
        try { check(); Console.WriteLine($"PASS {name}"); return 0; }
        catch (Exception error) { Console.Error.WriteLine($"FAIL {name}: {error.Message}"); return 1; }
    }
}
