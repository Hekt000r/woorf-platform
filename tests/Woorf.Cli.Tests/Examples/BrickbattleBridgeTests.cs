using Woorf.Engine.DataModel;
using Woorf.Engine.Datatypes;
using Woorf.Engine.Projects;
using Woorf.Engine.Physics;
using Woorf.Engine.Networking;
using Woorf.Engine.Scheduling;

static class BrickbattleBridgeTests
{
    internal static int Run(string directory)
    {
        CheckFoundation(directory, new(22, 1.2f, 131), 4, 2);
        CheckFoundation(directory, new(22, 1.2f, 131), 12, 4);
        CheckFoundation(directory, new(23, 1.2f, 125), 12, 4);
        var workspace = (Workspace)ProjectLoader.Load(directory).Game.Workspace;
        var decks = workspace.GetDescendants().OfType<Part>().Where(part => part.Name == "Path").ToArray();
        if (decks.Length != 4) throw new Exception("Expected all four Brickbattle bridge decks.");
        using var world = new PhysicsWorld(workspace, 0);
        foreach (var deck in decks)
        {
            new Explosion
            {
                Position = deck.CFrame.TransformPoint(new(0, 0, -deck.Size.Z / 2)),
                BlastRadius = 12,
                DestroyJointRadiusPercent = 0,
                Parent = workspace
            };
        }
        var probes = decks.SelectMany(deck => new[]
        {
            DropProbe(deck, PartType.Block, new(4, 1.2f, 2), -3),
            DropProbe(deck, PartType.Ball, new(2, 2, 2), 3),
        }).ToArray();
        for (var step = 0; step < 181; step++) world.Advance(step * PhysicsWorld.FixedStep);
        foreach (var (part, initial) in probes)
        {
            var change = part.Position - initial;
            var drift = new Vector3(change.X, 0, change.Z).Magnitude;
            if (drift > 0.05f || MathF.Abs(part.AssemblyLinearVelocity.Y) > 0.1f)
                throw new Exception($"{part.Shape} at {initial} moved by {change} after a blast on the welded deck.");
        }
        Console.WriteLine("PASS resting boxes and spheres stay in place on all four bridges after a blast");
        CheckTools(ProjectLoader.Load(directory));
        return 0;
    }

    private static void CheckFoundation(string directory, Vector3 position, int radius, int expected)
    {
        var workspace = (Workspace)ProjectLoader.Load(directory).Game.Workspace;
        using var world = new PhysicsWorld(workspace, 0);
        var tower = workspace.FindFirstChild("Doomspires")!.FindFirstChild("BLUE")!;
        var walls = tower.GetDescendants().OfType<BasePart>()
            .Where(part => part.Name == "WallBrickLong" && part.Position.Y < 19 && part.Position.X > 24)
            .ToDictionary(part => part, part => part.Position);
        var distant = workspace.GetDescendants().OfType<RigidJoint>()
            .Where(joint => joint.Part1?.Name == "Baseplate" && joint.Part0?.Position.X < -20).ToArray();
        new Explosion
        {
            Position = position,
            BlastRadius = radius,
            BlastPressure = radius == 12 ? 1000000 : 500000,
            Parent = workspace
        };
        if (distant.Length == 0 || distant.Any(joint => joint.IsDestroyed))
            throw new Exception("A local blast cut distant supports through the shared baseplate.");
        var joints = workspace.GetDescendants().OfType<RigidJoint>().ToArray();
        var released = walls.Keys.Count(wall => !joints.Any(joint => joint.Part0 == wall || joint.Part1 == wall));
        if (released != expected)
            throw new Exception($"Radius {radius} released {released} side bricks, expected {expected}.");
        for (var step = 0; step <= 60; step++) world.Advance(step * PhysicsWorld.FixedStep);
        var moved = walls.Count(pair => (pair.Key.Position - pair.Value).Magnitude > 3);
        if (moved != expected)
            throw new Exception($"Radius {radius} displaced {moved} side bricks, expected {expected}. " +
                string.Join(", ", walls.Select(pair => pair.Key.Position - pair.Value)));
        Console.WriteLine($"PASS radius {radius} displaced {moved} side bricks and preserved distant supports");
    }

    private static void CheckTools(LoadedProject project)
    {
        var clock = new BridgeClock();
        using var host = new LocalPlayHost(project, clock);
        var player = ((Players)project.Game.GetService("Players")).GetPlayers().Single();
        var root = player.Character!.PrimaryPart!;
        root.Position = new(0, 130.4f, 37.5f);
        var position = new Vector3(0, 128.4f, 47.5f);
        Fire("Trowel", position);
        Advance(1.3);
        var bricks = project.Game.Workspace.FindFirstChild("WallHolder")!.GetChildren().OfType<Part>().ToArray();
        if (bricks.Length != 12) throw new Exception("The trowel must build twelve bricks on the bridge.");
        var first = bricks.Select(brick => brick.Position).ToArray();
        Advance(1.3);
        foreach (var (brick, start) in bricks.Zip(first))
            if ((brick.Position - start).Magnitude > 0.1f)
                throw new Exception($"A completed wall brick drifted {brick.Position - start} on the level bridge.");

        var camera = ((Workspace)host.Game.Workspace).CurrentCamera!;
        root.Position = new(0, 130.4f, 69);
        var head = (BasePart)player.Character.FindFirstChild("Head")!;
        camera.CFrame = CFrame.LookAlong(new(0, 140, 60), new(0, -10, 9), new(0, 1, 0));
        host.Pump();
        Fire("Timebomb", camera.CFrame.Rotation.WithPosition(head.Position) * new CFrame(new Vector3(0, 4, -2)));
        var bomb = (Part)project.Game.Workspace.FindFirstChild("BombHolder")!.GetChildren().Single();
        var planted = bomb.Position;
        Advance(2);
        var travel = bomb.Position - planted;
        if (MathF.Abs(travel.X) > 0.05f || MathF.Abs(travel.Z) > 0.05f || travel.Y >= 0)
            throw new Exception($"The planted timebomb moved {travel} instead of settling vertically.");
        Console.WriteLine("PASS imported trowel and timebomb stay in place on the bridge");

        var topBrick = bricks.MaxBy(brick => brick.Position.Y)!;
        var weld = topBrick.GetChildren().OfType<RigidJoint>().Single();
        new Explosion
        {
            Position = topBrick.Position - new Vector3(0.2f, 0, 0),
            BlastRadius = 0.25,
            Parent = project.Game.Workspace
        };
        if (weld.IsDestroyed)
            throw new Exception("A tiny blast should exclude the oversized trowel brick.");
        new Explosion
        {
            Position = topBrick.Position - new Vector3(0.2f, 0, 0),
            BlastRadius = 4,
            Parent = project.Game.Workspace
        };
        if (!weld.IsDestroyed || topBrick.AssemblyLinearVelocity.X <= 0)
            throw new Exception("A blast must still break the trowel weld and push the released brick.");
        Console.WriteLine("PASS a blast breaks a trowel weld and pushes the released brick");

        void Advance(double duration)
        {
            var end = clock.Time + duration;
            while (clock.Time < end)
            {
                clock.Time += 1d / 60;
                if (host.Pump() != 0) throw new Exception("Brickbattle bridge simulation failed.");
            }
        }

        void Fire(string toolName, object target)
        {
            host.ToggleTool((Tool)host.Player.FindFirstChild("Backpack")!.FindFirstChild(toolName)!);
            if (host.Pump() != 0) throw new Exception($"Could not equip {toolName}.");
            var tool = player.Character!.FindFirstChild(toolName)!;
            ((RemoteEvent)tool.FindFirstChild("Fire")!).OnServerEvent.Fire(player, target);
            if (host.Pump() != 0) throw new Exception($"Could not activate {toolName}.");
        }
    }

    private sealed class BridgeClock : IRuntimeClock
    {
        internal double Time;
        public double ElapsedSeconds => Time;
        public void Sleep(TimeSpan duration) => Time += duration.TotalSeconds;
    }

    private static (Part Part, Vector3 Initial) DropProbe(Part deck, PartType shape, Vector3 size, float across)
    {
        var initial = deck.CFrame.TransformPoint(new(across, deck.Size.Y / 2 + size.Y / 2 + 0.25f, 0));
        var part = new Part { Size = size, Position = initial, Shape = shape };
        part.Parent = deck.GetAncestors().OfType<Workspace>().Single();
        return (part, initial);
    }
}
