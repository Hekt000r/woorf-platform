using System.Diagnostics;
using Woorf.Engine.DataModel;
using Woorf.Engine.Datatypes;
using Woorf.Engine.Networking;
using Woorf.Engine.Projects;
using Woorf.Engine.Scheduling;

internal static class BrickbattleToolTests
{
    internal static int Run(string directory)
    {
        var project = ProjectLoader.Load(directory);
        var clock = new TestClock();
        using var host = new LocalPlayHost(project, clock);
        var player = ((Players)project.Game.GetService("Players")).GetPlayers().Single();
        CheckTowerSpawn(project.Game, player, host, clock);
        var root = player.Character!.PrimaryPart!;
        root.Position = new(0, 1000, 0);
        root.Anchored = true;
        var failed = 0;
        foreach (var check in new Action[]
        {
            () => CheckSword(player, host, clock),
            () => CheckRocket(project.Game, player, host, clock),
            () => CheckRocket(project.Game, player, host, clock, 4),
            () => CheckBomb(project.Game, player, host, clock),
            () => CheckTrowel(project.Game, player, host, clock),
            () => CheckTowerRocket(project.Game, player, host, clock),
        })
        {
            try { check(); }
            catch (Exception error) { Console.Error.WriteLine(error.Message); failed++; }
        }
        return failed == 0 ? 0 : 1;
    }

    private static void CheckTowerSpawn(DataModel game, Player player, LocalPlayHost host, TestClock clock)
    {
        var first = player.Character!;
        CheckPad();
        SetCustomOrder(game, player, host);
        Advance(host, clock, 0.2);
        var backpack = host.Player.FindFirstChild("Backpack")!;
        var initialSlots = CaptureSlots();
        if (initialSlots.Length != 6 || initialSlots[0] != "Superball")
            throw new Exception($"The Brickbattle hotbar must display the selected order. Got {string.Join(", ", initialSlots)}.");
        ClickFirstSlot(host, (GuiInstance)Hotbar().FindFirstChild("1")!, player, initialSlots[0]);
        Instance? backpackOnRespawn = null;
        var connection = host.Player.CharacterAdded.Connect(_ => backpackOnRespawn = host.Player.FindFirstChild("Backpack"));
        host.SendInput(default, false, true);
        var players = (Players)game.GetService("Players");
        Advance(host, clock, players.RespawnTime + 0.2);
        if (player.Character == first) throw new Exception("Reset must respawn the Brickbattle player.");
        connection.Disconnect();
        var replacement = host.Player.FindFirstChild("Backpack");
        if (replacement is null || replacement == backpack || backpackOnRespawn != replacement)
            throw new Exception("Client CharacterAdded must find the new backpack after respawn.");
        if (!CaptureSlots().SequenceEqual(initialSlots))
            throw new Exception("The hotbar must retain its slot order after respawn.");
        ClickFirstSlot(host, (GuiInstance)Hotbar().FindFirstChild("1")!, player, initialSlots[0]);
        PressSlotKey(host);
        if (player.Character!.GetChildren().OfType<Tool>().Any())
            throw new Exception("The first number key must unequip the selected tool after respawn.");
        PressSlotKey(host);
        if (player.Character!.GetChildren().OfType<Tool>().SingleOrDefault()?.Name != initialSlots[0])
            throw new Exception($"Pressing 1 must equip {initialSlots[0]} after respawn.");
        PressSlotKey(host);
        CheckPad();
        var respawned = player.Character!;
        Advance(host, clock, 1);
        if (player.Character != respawned || respawned.FindFirstChild("Humanoid") is not Humanoid { Health: > 0 })
            throw new Exception("The respawned Brickbattle player must stay alive on the tower.");
        CheckPad();
        Console.WriteLine("PASS Brickbattle joins and respawns on its team tower");
        Console.WriteLine("PASS Brickbattle respawn keeps hotbar slots and equips replacement tools");

        Instance Hotbar() => host.Player.FindFirstChild("PlayerGui")!.FindFirstChild("BackpackGui")!
            .FindFirstChild("Backpack")!.FindFirstChild("Hotbar")!;

        string[] CaptureSlots() => Hotbar().GetChildren().OfType<GuiInstance>()
            .Where(slot => slot.ClassName == "TextButton").OrderBy(slot => int.Parse(slot.Name))
            .Select(slot => ((GuiInstance)slot.FindFirstChild("ToolName")!).Get<string>("Text"))
            .Where(name => name.Length > 0).ToArray();

        void CheckPad()
        {
            var position = player.Character!.PrimaryPart!.Position;
            if (player.Neutral || !game.Workspace.GetDescendants().OfType<SpawnLocation>().Any(pad =>
                pad.Enabled && !pad.Neutral && pad.TeamColor == player.TeamColor &&
                MathF.Abs(pad.Position.X - position.X) < 1 && MathF.Abs(pad.Position.Z - position.Z) < 1 &&
                position.Y > pad.Position.Y && position.Y < pad.Position.Y + 6))
                throw new Exception($"Expected a matching tower spawn, got team {player.Team?.Name ?? "none"} at {position}.");
        }
    }

    internal static int RunCollapse(string directory, bool render = false)
    {
        var project = ProjectLoader.Load(directory);
        var clock = new TestClock();
        using var host = new LocalPlayHost(project, clock);
        using var scene = new WorkspaceScene(host.Game.Workspace);
        using var window = render ? new Woorf.Graphics.Platform.OpenGlWindow("Tower collapse", 640, 360, false) : null;
        using var renderer = window != null ? new Woorf.Graphics.OpenGlRenderer(window) : null;
        var camera = new Woorf.Graphics.PerspectiveCamera { Position = new(-100, 85, 170), Target = new(0, 60, 140) };
        var workspace = (Workspace)project.Game.Workspace;
        var tower = workspace.FindFirstChild("Doomspires")!.FindFirstChild("BLUE")!;
        var bricks = tower.GetDescendants().OfType<BasePart>().ToArray();
        var middle = (bricks.Min(p => p.Position.X) + bricks.Max(p => p.Position.X)) / 2;
        var side = bricks.Where(p => p.Position.X < middle).ToHashSet();
        Advance(host, clock, 0.25);
        foreach (var joint in workspace.GetDescendants().OfType<RigidJoint>()
            .Where(j => j.Part0 != null && side.Contains(j.Part0) || j.Part1 != null && side.Contains(j.Part1)).ToArray())
            joint.Destroy();
        foreach (var part in side)
        {
            part.Anchored = false;
            part.AssemblyLinearVelocity = new(-100, 10, 0);
        }
        for (var frame = 1; frame <= 300; frame++)
        {
            clock.Time += 1d / 60;
            if (host.Pump() != 0) throw new Exception($"Brickbattle failed on collapse frame {frame}.");
            var items = scene.Capture();
            renderer?.Draw(items, camera);
            window?.Present();
        }
        var escaped = side.Count(part => part.IsDescendantOf(workspace) && part.Position.Y < -500);
        var removed = side.Count(part => !part.IsDescendantOf(workspace));
        Console.WriteLine($"Tower collapse: {side.Count} released, {removed} removed, {escaped} below the world after 300 frames.");
        return side.Count >= 30 && removed > 0 && escaped == 0 ? 0 : 1;
    }

    internal static int RunVolley(string directory, bool cascade = false, bool realtime = false, bool render = false)
    {
        var game = ProjectLoader.Load(directory);
        var clock = new TestClock();
        using var host = new LocalPlayHost(game, clock);
        var authority = game.Game;
        var player = ((Players)authority.GetService("Players")).GetPlayers().Single();
        var tool = Equip(host, player, "RocketLauncher");
        var tower = authority.Workspace.FindFirstChild("Doomspires")!
            .FindFirstChild(player.Team?.Name == "BLUE" ? "GREEN" : "BLUE")!;
        var bricks = tower.GetDescendants().OfType<BasePart>()
            .Where(part => !part.Anchored && (cascade ? part.Name.StartsWith("WallBrick") : part.Name == "WallBrick"))
            .ToDictionary(part => part, part => part.Position);
        var minX = bricks.Values.Min(position => position.X);
        var maxX = bricks.Values.Max(position => position.X);
        var minZ = bricks.Values.Min(position => position.Z);
        var maxZ = bricks.Values.Max(position => position.Z);
        var targets = bricks.Values.Where(position => position.X < minX + 1 || position.X > maxX - 1 ||
                position.Z < minZ + 1 || position.Z > maxZ - 1)
            .OrderBy(position => position.Y).ThenBy(position => position.X).ThenBy(position => position.Z).ToArray();
        if (cascade)
            targets = bricks.Values.Where(p => p.Y < 16 && p.X < (minX + maxX) / 2)
                .OrderBy(p => p.Y).ThenBy(p => p.Z).ToArray();
        var root = player.Character!.PrimaryPart!;
        var head = (BasePart)player.Character.FindFirstChild("Head")!;
        root.Anchored = true;
        root.Position += targets[targets.Length / 2] - new Vector3(45, 0, 0) - head.Position;
        Advance(host, clock, 0.25);

        var impacts = 0;
        var connection = authority.Workspace.GetSignal("DescendantAdded").Connect(args =>
        {
            if (args[0] is BasePart { Name: "ExplosionFlash" }) impacts++;
        });
        var fire = (RemoteEvent)tool.FindFirstChild("Fire")!;
        var shots = cascade ? targets.Length : 24;
        var headPosition = head.Position;
        for (var index = 0; index < shots; index++)
        {
            var target = targets[index * targets.Length / shots];
            // Give each shot a clear approach from its target's outside face.
            var outward = target.X < minX + 1 ? new Vector3(-1, 0, 0)
                : target.X > maxX - 1 ? new Vector3(1, 0, 0)
                : target.Z < minZ + 1 ? new Vector3(0, 0, -1) : new Vector3(0, 0, 1);
            if (cascade) outward = new Vector3(target.X - (minX + maxX) / 2, 0, target.Z - (minZ + maxZ) / 2).Unit;
            head.Position = target + outward * 18;
            fire.OnServerEvent.Fire(player, target);
        }
        head.Position = headPosition;

        var frames = new List<double>();
        var stamp = Stopwatch.GetTimestamp();
        using var window = render ? new Woorf.Graphics.Platform.OpenGlWindow("Rocket cascade", 640, 360, false) : null;
        using var renderer = window == null ? null : new Woorf.Graphics.OpenGlRenderer(window);
        using var scene = render ? new WorkspaceScene(host.Game.Workspace) : null;
        var targetCenter = targets[targets.Length / 2];
        var camera = new Woorf.Graphics.PerspectiveCamera
        {
            Position = new(targetCenter.X - 105, targetCenter.Y + 70, targetCenter.Z + 40),
            Target = new(targetCenter.X, targetCenter.Y + 45, targetCenter.Z)
        };
        if (realtime)
        {
            var elapsed = Stopwatch.StartNew();
            var previous = TimeSpan.Zero;
            do
            {
                var next = elapsed.Elapsed;
                clock.Time += Math.Max(1d / 60, (next - previous).TotalSeconds);
                previous = next;
                if (host.Pump() != 0) throw new Exception("Rocket cascade failed.");
                if (renderer != null)
                {
                    window!.PollEvents(false);
                    renderer.Draw(scene!.Capture(), camera);
                    window.Present();
                }
                frames.Add((elapsed.Elapsed - next).TotalMilliseconds);
                if (frames[^1] < 16.67) Thread.Sleep(TimeSpan.FromMilliseconds(16.67 - frames[^1]));
            } while (elapsed.Elapsed.TotalSeconds < 6);
        }
        else Advance(host, clock, cascade ? 3 : 2, () =>
        {
            frames.Add(Stopwatch.GetElapsedTime(stamp).TotalMilliseconds);
            stamp = Stopwatch.GetTimestamp();
        });
        connection.Disconnect();
        frames.Sort();
        var p95 = frames[(int)Math.Ceiling(frames.Count * 0.95) - 1];
        var displaced = bricks.Count(entry => (entry.Key.Position - entry.Value).Magnitude > 1);
        Console.WriteLine($"Brickbattle volley: {impacts}/{shots} impacts, {displaced} displaced bricks, " +
            $"{frames.Sum():F0} ms total, {p95:F1} ms p95, {frames[^1]:F1} ms max");
        var upper = bricks.Count(entry => entry.Value.Y > 28 && (entry.Key.Position - entry.Value).Magnitude > 1);
        if (cascade) Console.WriteLine($"Lower-support volley displaced {upper} upper wall bricks.");
        if (render && p95 > 80)
        {
            Console.Error.WriteLine($"FAIL rendered rocket cascade exceeded the 80 ms p95 budget ({p95:F1} ms).");
            return 1;
        }
        return (cascade ? upper >= 40 && impacts == shots : impacts >= shots / 2) && displaced >= 12 ? 0 : 1;
    }

    private static void ClickFirstSlot(LocalPlayHost host, GuiInstance slot, Player player, string toolName)
    {
        var scene = new Woorf.Engine.Gui.GuiScene();
        scene.Capture(host.Player.FindFirstChild("PlayerGui"), 1280, 720);
        var position = slot.Get<Vector2>("AbsolutePosition");
        var size = slot.Get<Vector2>("AbsoluteSize");
        var x = position.X + size.X / 2;
        var y = position.Y + size.Y / 2;
        scene.Pointer(x, y, true);
        scene.Pointer(x, y, false);
        if (host.Pump() != 0 || player.Character!.GetChildren().OfType<Tool>().SingleOrDefault()?.Name != toolName)
            throw new Exception($"Clicking the displayed first slot at {x}, {y} must equip {toolName}.");
    }

    private static void PressSlotKey(LocalPlayHost host)
    {
        var input = (UserInputService)host.Game.GetService("UserInputService");
        GuiViewer.UpdateNumberKeys(input, [new("1", false)], _ => false, host.Game.CoreOverlay.IsBackpackEnabled);
        if (host.Pump() != 0) throw new Exception("Processing the Brickbattle number key failed.");
    }

    private static void SetCustomOrder(DataModel game, Player player, LocalPlayHost host)
    {
        var remote = (RemoteEvent)game.GetService("ReplicatedStorage").FindFirstChild("Remotes")!.FindFirstChild("Backpack")!;
        var order = game.GetService("StarterPack").GetChildren().OfType<Tool>().Reverse()
            .Select((tool, index) => new KeyValuePair<object, object?>((double)(index + 1), tool.Name)).ToArray();
        remote.OnServerEvent.Fire(player, new Woorf.Engine.Scripting.LuaTableValue(order));
        if (host.Pump() != 0) throw new Exception("Updating the Brickbattle tool order failed.");
    }

    private static void CheckSword(Player player, LocalPlayHost host, TestClock clock)
    {
        Equip(host, player, "Sword");
        Advance(host, clock, 1);
        var serverSword = (Tool?)player.Character?.FindFirstChild("Sword")
            ?? throw new Exception("The imported sword must equip on the server.");
        if (!serverSword.Activated.HasConnections)
            throw new Exception("The imported sword server script must connect its activation callback.");
        UseTool(host);
        Advance(host, clock, 0.1);
        UseTool(host);
        Advance(host, clock, 0.15);
        var root = player.Character!.PrimaryPart!;
        if (!root.GetChildren().OfType<BodyVelocity>().Any())
            throw new Exception($"A double attack must start the imported sword lunge. Manual activation: {serverSword.ManualActivationOnly}. Animations: {string.Join(", ", serverSword.GetChildren().OfType<ValueObject>().Select(value => value.Value))}.");
        Advance(host, clock, 1);
        if (root.GetChildren().OfType<BodyVelocity>().Any())
            throw new Exception("The imported sword lunge left its lift force attached.");
        Console.WriteLine("PASS imported sword double attack ends its lunge lift");
    }

    private static void CheckRocket(DataModel game, Player player, LocalPlayHost host, TestClock clock, int distance = 18)
    {
        Equip(host, player, "RocketLauncher");
        Advance(host, clock, 0.1);
        var head = (BasePart)player.Character!.FindFirstChild("Head")!;
        var wall = (Part)Instance.Create("Part");
        wall.Anchored = true;
        wall.Size = new(2, 40, 20);
        wall.Position = head.Position + new Vector3(distance, 0, 0);
        wall.Parent = game.Workspace;
        Advance(host, clock, 0.05);
        var explosions = 0;
        var sawClientFlash = false;
        var connection = game.Workspace.GetSignal("DescendantAdded").Connect(args =>
        {
            if (args[0] is Explosion { Visible: true }) explosions++;
        });
        var camera = ((Workspace)host.Game.Workspace).CurrentCamera!;
        camera.CFrame = CFrame.LookAlong(head.Position, new(1, 0, 0), new(0, 1, 0));
        var mouse = host.Player.GetMouse();
        var previousFov = camera.FieldOfView;
        if (distance == 18)
        {
            camera.Resize(200, 100);
            camera.FieldOfView = 90;
            camera.CFrame += new Vector3(-10, 0, 0);
            mouse.SetPointer(110, 40);
        }
        UseTool(host);
        Advance(host, clock, 0.1, CheckClientFlash);
        if (distance == 18)
        {
            mouse.SetPointer(-1, -1);
            camera.FieldOfView = previousFov;
            var rocket = game.Workspace.FindFirstChild("Rocket") as BasePart
                ?? throw new Exception("The imported rocket must launch.");
            // The wall face is 27 studs from the camera and 17 from the head.
            var expected = new Vector3(17, 5.4f, 5.4f).Unit * 60;
            if ((rocket.AssemblyLinearVelocity - expected).Magnitude > 0.05f)
                throw new Exception($"Off-center aim expected {expected}, got {rocket.AssemblyLinearVelocity}.");
        }
        Advance(host, clock, 1, CheckClientFlash);
        connection.Disconnect();
        if (explosions != 1 || game.Workspace.FindFirstChild("Rocket") is not null)
            throw new Exception($"The imported rocket must detonate once against a wall {distance} studs away.");
        if (!sawClientFlash || host.Game.Workspace.FindFirstChild("ExplosionFlash") is not null)
            throw new Exception("The client must receive a temporary rocket impact flash that raycasts ignore.");
        wall.Destroy();
        Console.WriteLine($"PASS imported rocket detonates on impact at {distance} studs");

        void CheckClientFlash()
        {
            if (host.Game.Workspace.FindFirstChild("ExplosionFlash") is BasePart { CanQuery: false })
                sawClientFlash = true;
        }
    }

    private static void CheckTowerRocket(DataModel game, Player player, LocalPlayHost host, TestClock clock)
    {
        Equip(host, player, "RocketLauncher");
        var tower = game.Workspace.FindFirstChild("Doomspires")!.FindFirstChild(player.Team?.Name == "BLUE" ? "GREEN" : "BLUE")!;
        var brick = tower.GetDescendants().OfType<BasePart>()
            .Where(part => part is { Name: "WallBrick", Anchored: false }).MinBy(part => part.Position.X)!;
        var target = brick.Position;
        var towerBricks = tower.GetDescendants().OfType<BasePart>()
            .Where(part => part.Name == "WallBrick").ToDictionary(part => part, part => part.Position);
        var root = player.Character!.PrimaryPart!;
        var head = (BasePart)player.Character.FindFirstChild("Head")!;
        root.Position += target - new Vector3(50, 0, 0) - head.Position;
        Advance(host, clock, 0.1);
        var blasts = new List<Vector3>();
        var connection = game.Workspace.GetSignal("DescendantAdded").Connect(args =>
        {
            if (args[0] is BasePart { Name: "ExplosionFlash" } flash) blasts.Add(flash.Position);
        });
        var camera = ((Workspace)host.Game.Workspace).CurrentCamera!;
        camera.CFrame = CFrame.LookAlong(head.Position, target - head.Position, new(0, 1, 0));
        UseTool(host);
        var elapsed = Stopwatch.StartNew();
        Advance(host, clock, 1.5);
        elapsed.Stop();
        connection.Disconnect();
        if (blasts.Count != 1 || (blasts[0] - target).Magnitude > 4 || game.Workspace.FindFirstChild("Rocket") is not null)
            throw new Exception($"Expected one rocket impact at an imported {tower.Name} wall brick at {target}. Found: {string.Join(", ", blasts)}.");
        var displaced = towerBricks.Count(entry => (entry.Key.Position - entry.Value).Magnitude > 1);
        if (displaced == 0) throw new Exception("Expected the imported rocket to displace enemy tower bricks.");
        Console.WriteLine($"PASS imported rocket displaces {displaced} enemy tower bricks ({elapsed.Elapsed.TotalMilliseconds:F0} ms for 1.5 simulated seconds)");
    }

    private static void CheckBomb(DataModel game, Player player, LocalPlayHost host, TestClock clock)
    {
        Equip(host, player, "Timebomb");
        Advance(host, clock, 0.1);
        var floor = (Part)Instance.Create("Part");
        floor.Anchored = true;
        floor.Position = player.Character!.PrimaryPart!.Position - new Vector3(0, 6, 0);
        floor.Size = new(40, 2, 40);
        floor.Parent = game.Workspace;
        var holder = game.Workspace.FindFirstChild("BombHolder")!;
        UseTool(host);
        Advance(host, clock, 0.1);
        var bomb = holder.GetChildren().OfType<BasePart>().SingleOrDefault()
            ?? throw new Exception("The imported timebomb must be placed by activating the tool.");
        var blastCount = 0;
        var flashCount = 0;
        var connection = game.Workspace.GetSignal("DescendantAdded").Connect(args =>
        {
            if (args[0] is Explosion { Visible: true }) blastCount++;
            if (args[0] is BasePart { Name: "ExplosionFlash", CanCollide: false, CanTouch: false }) flashCount++;
        });
        Advance(host, clock, 5);
        connection.Disconnect();
        if (!bomb.IsDestroyed || blastCount != 1)
            throw new Exception("The imported timebomb must detonate once when its fuse ends.");
        if (flashCount != 1 || game.Workspace.FindFirstChild("ExplosionFlash") is not null)
            throw new Exception("The imported timebomb must show a single temporary, nonphysical blast flash.");
        Console.WriteLine("PASS imported timebomb detonates after its fuse");
    }

    private static void CheckTrowel(DataModel game, Player player, LocalPlayHost host, TestClock clock)
    {
        var tool = Equip(host, player, "Trowel");
        var position = player.Character!.PrimaryPart!.Position + new Vector3(10, -3, 0);
        using var scene = new WorkspaceScene(host.Game.Workspace);
        var before = scene.Capture().Length;
        ((RemoteEvent)tool.FindFirstChild("Fire")!).OnServerEvent.Fire(player, position);
        Advance(host, clock, 0.75, () => scene.Capture());
        if (game.Workspace.FindFirstChild("WallHolder")?.GetChildren().OfType<BasePart>().Count() != 12)
            throw new Exception("The imported trowel must place a full 12-brick wall.");
        if (scene.Capture().Length < before + 12 || scene.FullScans != 1)
            throw new Exception("The trowel wall should appear in the client scene without a second workspace traversal.");
        Console.WriteLine("PASS imported trowel places a full wall without rescanning Workspace");
    }

    private static Tool Equip(LocalPlayHost host, Player player, string name)
    {
        if (player.Character?.FindFirstChild(name) is Tool equipped) return equipped;
        host.ToggleTool((Tool)host.Player.FindFirstChild("Backpack")!.FindFirstChild(name)!);
        if (host.Pump() != 0) throw new Exception("Brickbattle equip failed.");
        return (Tool?)player.Character?.FindFirstChild(name)
            ?? throw new Exception($"The imported {name} must equip on the server.");
    }

    private static void UseTool(LocalPlayHost host)
    {
        host.UseTool(true);
        host.UseTool(false);
    }

    private static void Advance(LocalPlayHost host, TestClock clock, double duration, Action? captureFrame = null)
    {
        var end = clock.Time + duration;
        while (clock.Time < end)
        {
            clock.Time += 1d / 60;
            if (host.Pump() != 0) throw new Exception("Brickbattle script execution failed.");
            captureFrame?.Invoke();
        }
    }

    private sealed class TestClock : IRuntimeClock
    {
        internal double Time;
        public double ElapsedSeconds => Time;
        public void Sleep(TimeSpan duration) => Time += duration.TotalSeconds;
    }
}
