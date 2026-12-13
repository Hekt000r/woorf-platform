using Woorf.Engine.DataModel;
using Woorf.Engine.Networking;
using Woorf.Engine.Scheduling;

internal static class ToolTests
{
    internal static int Run()
    {
        CheckScriptedEquip();
        CheckWallPlacementDoesNotScheduleScripts();
        CheckVisualHeadDoesNotRebuildContacts();
        CheckSteppedWait();
        CheckCharacterHead();
        CheckBeam();
        CheckRenderBinding();
        CheckRenderReplacement();
        var game = new DataModel();
        var template = (Tool)Instance.Create("Tool");
        template.Name = "Marker";
        template.RequiresHandle = false;
        template.Parent = game.GetService("StarterPack");
        var script = (ScriptInstance)Instance.Create("Script");
        script.Parent = template;
        script.ScriptSource = """
            local tool = script.Parent
            assert(tool:IsA("BackpackItem") and not tool.RequiresHandle)
            tool.Equipped:Connect(function() tool:SetAttribute("EquippedByServer", true) end)
            tool.Activated:Connect(function() tool:SetAttribute("UsedByServer", true) end)
            """;
        var localScript = (ScriptInstance)Instance.Create("LocalScript");
        localScript.Parent = template;
        localScript.ScriptSource = """
            script.Parent.Activated:Connect(function() print("local tool activated") end)
            """;
        using var host = new LocalPlayHost(new(game, []), new MonotonicClock());
        var tool = host.Player.FindFirstChild("Backpack")?.FindFirstChild("Marker") as Tool
            ?? throw new Exception("StarterPack tool must replicate to the player's Backpack.");
        var activated = 0;
        var released = 0;
        tool.Activated.Connect(_ => activated++);
        tool.Deactivated.Connect(_ => released++);
        var humanoid = (Humanoid)host.Player.Character!.FindFirstChild("Humanoid")!;
        host.Pump();
        var hotbar = new Woorf.Engine.Gui.ToolHotbar(host.Player, host.ToggleTool, host.UseTool);
        if (!hotbar.Capture(800, 600, true).Any(item => item.Content == "1  Marker") || !hotbar.KeyDown("1"))
            throw new Exception("The first starter tool must be visible and selectable in slot 1.");
        if (host.Pump() != 0) throw new Exception("Equip replication failed.");
        hotbar.Pointer(400, 300, true, false);
        hotbar.Pointer(400, 300, false, false);
        if (host.Pump() != 0 || tool.GetAttribute("UsedByServer") is not true ||
            tool.GetAttribute("EquippedByServer") is not true || !host.Game.ScriptOutput.Contains("local tool activated"))
            throw new Exception("Authoritative tool scripts must receive equip and activation.");
        if (tool.Parent != host.Player.Character || activated != 1 || released != 1)
            throw new Exception("Equipped tools must activate and deactivate.");
        tool.Enabled = false;
        tool.Activate();
        tool.Enabled = true;
        tool.RequiresHandle = true;
        tool.Activate();
        if (activated != 1) throw new Exception("Disabled and handleless tools must not activate.");
        humanoid.UnequipTools();
        if (tool.Parent?.ClassName != "Backpack") throw new Exception("Unequip must return the tool to Backpack.");
        ((Players)game.GetService("Players")).RespawnTime = 0;
        var oldBackpack = host.Player.FindFirstChild("Backpack");
        host.SendInput(default, false, true);
        if (host.Pump() != 0 || host.Player.FindFirstChild("Backpack") is not { } newBackpack ||
            newBackpack == oldBackpack || newBackpack.FindFirstChild("Marker") is not Tool)
            throw new Exception("Respawn must replace the backpack and clone starter tools again.");
        using (var session = new Woorf.Engine.Scripting.LuauSession(new DataModel(), new MonotonicClock()))
        {
            if (session.Execute("""
                local tool = Instance.new("Tool")
                tool.Enabled = false
                tool.RequiresHandle = false
                tool.GripPos = Vector3.new(1, 2, 3)
                assert(not tool.Enabled and not tool.RequiresHandle and tool.Grip.Position.X == 1)
                """, "tool-api") != 0)
                throw new Exception("Luau Tool properties must round-trip.");
        }
        Console.WriteLine("PASS tool spawn, hotbar, authoritative and client activation, and Luau properties");
        return 0;
    }

    private static void CheckWallPlacementDoesNotScheduleScripts()
    {
        var game = new DataModel();
        using var session = new Woorf.Engine.Scripting.LuauSession(game, new ToolClock());
        using var lifecycle = new Woorf.Engine.Scripting.ScriptLifecycle(game, session, false);
        lifecycle.Synchronize();
        var wall = Instance.Create("Folder");
        wall.Parent = game.Workspace;
        var brick = Instance.Create("Part");
        brick.Parent = wall;
        if (lifecycle.HasPending)
            throw new Exception("Placing a wall without scripts must not schedule a script lifecycle scan.");
    }

    private static void CheckVisualHeadDoesNotRebuildContacts()
    {
        var workspace = (Workspace)new DataModel().Workspace;
        for (var index = 0; index < 512; index++)
            new Part { Anchored = true, Position = new(index * 8, 0, 0), Parent = workspace };
        var head = new Part { Anchored = true, CanCollide = false, CanTouch = false, Parent = workspace };
        using var physics = new Woorf.Engine.Physics.PhysicsWorld(workspace, 0);
        physics.Advance(0);
        var stationary = Measure(false);
        var moving = Measure(true);
        if (moving > stationary + 4096)
            throw new Exception($"Moving a visual-only head allocated {moving - stationary} extra bytes rebuilding contacts.");

        long Measure(bool shouldMove)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var frame = 1; frame <= 4; frame++)
            {
                if (shouldMove) head.Position = new(frame, 3, 0);
                physics.Advance(0);
            }
            return GC.GetAllocatedBytesForCurrentThread() - before;
        }
    }

    private static void CheckSteppedWait()
    {
        var clock = new ToolClock();
        using var session = new Woorf.Engine.Scripting.LuauSession(new DataModel(), clock);
        if (session.Execute("""
            task.spawn(function()
                local time, delta = game:GetService("RunService").Stepped:wait()
                assert(time == 0.125 and delta == 0.125)
                workspace:SetAttribute("Stepped", true)
            end)
            """, "tool-stepped") != 0) throw new Exception("Stepped fixture failed to start.");
        session.Step(0);
        clock.Time = 0.125;
        session.Step(clock.Time);
        if (session.HasFailed || session.Execute("assert(workspace:GetAttribute('Stepped'))", "tool-stepped-result") != 0)
            throw new Exception("Stepped:wait() must resume with frame time and delta.");
    }

    private static void CheckCharacterHead()
    {
        var game = new DataModel();
        using var host = new LocalPlayHost(new(game, []), new ToolClock());
        var character = ((Players)game.GetService("Players")).GetPlayers().Single().Character!;
        var root = character.PrimaryPart!;
        root.Position = new(20, 30, 40);
        host.Pump();
        if (host.Player.Character?.FindFirstChild("Head") is not BasePart head
            || head.Position != new Woorf.Engine.Datatypes.Vector3(20, 32.5f, 40)
            || head.CanCollide || head.CanTouch)
            throw new Exception("Spawned players need a replicated Head that follows their root without collisions.");
    }

    private sealed class ToolClock : IRuntimeClock
    {
        internal double Time;
        public double ElapsedSeconds => Time;
        public void Sleep(TimeSpan duration) => Time += duration.TotalSeconds;
    }

    private static void CheckBeam()
    {
        using var session = new Woorf.Engine.Scripting.LuauSession(new DataModel(), new ToolClock());
        if (session.Execute("""
            local beam = Instance.new("Beam")
            local attachment = Instance.new("Attachment")
            beam.Attachment0 = attachment
            beam.Width0 = 2
            beam.Segments = 50
            beam.CurveSize1 = -8
            beam.Enabled = false
            beam.Transparency = NumberSequence.new(0.5)
            assert(beam.Attachment0 == attachment and beam.Width0 == 2)
            assert(beam.Segments == 50 and beam.CurveSize1 == -8 and not beam.Enabled)
            """, "tool-beam") != 0) throw new Exception("The trajectory script must be able to configure a Beam.");
    }

    private static void CheckRenderBinding()
    {
        var clock = new ToolClock();
        var game = new DataModel();
        ((RunService)game.GetService("RunService")).IsClientRuntime = true;
        using var session = new Woorf.Engine.Scripting.LuauSession(game, clock);
        if (session.Execute("""
            local run = game:GetService("RunService")
            run:BindToRenderStep("second", 300, function(delta)
                assert(delta == 0.125 and workspace:GetAttribute("RenderOrder") == "first")
                workspace:SetAttribute("RenderOrder", "first,second")
                run:UnbindFromRenderStep("second")
            end)
            run:BindToRenderStep("first", 100, function()
                workspace:SetAttribute("RenderOrder", "first")
            end)
            """, "tool-render-binding") != 0) throw new Exception("Render binding fixture failed to start.");
        clock.Time = 0.125;
        session.Step(clock.Time);
        if (game.Workspace.GetAttribute("RenderOrder") is not "first,second")
            throw new Exception("Render bindings must run in priority order.");
        clock.Time = 0.25;
        session.Step(clock.Time);
        if (game.Workspace.GetAttribute("RenderOrder") is not "first")
            throw new Exception("Unbinding during a render callback must prevent later invocations.");
    }

    private static void CheckRenderReplacement()
    {
        var clock = new ToolClock();
        var game = new DataModel();
        ((RunService)game.GetService("RunService")).IsClientRuntime = true;
        using var session = new Woorf.Engine.Scripting.LuauSession(game, clock);
        if (session.Execute("""
            local run = game:GetService("RunService")
            run:BindToRenderStep("later", 300, function()
                workspace:SetAttribute("Replacement", "stale")
            end)
            run:BindToRenderStep("replace", 100, function()
                run:BindToRenderStep("later", 300, function()
                    workspace:SetAttribute("Replacement", "next frame")
                end)
                run:UnbindFromRenderStep("replace")
            end)
            """, "render-replacement") != 0) throw new Exception("Render replacement fixture failed to start.");
        clock.Time = 0.125;
        session.Step(clock.Time);
        if (game.Workspace.GetAttribute("Replacement") is not null)
            throw new Exception("Replacing a pending render binding ran a callback from the wrong frame.");
        clock.Time = 0.25;
        session.Step(clock.Time);
        if (game.Workspace.GetAttribute("Replacement") is not "next frame")
            throw new Exception("The replacement render binding did not run on the next frame.");
    }

    private static void CheckScriptedEquip()
    {
        var game = new DataModel();
        var template = (Tool)Instance.Create("Tool");
        template.RequiresHandle = false;
        template.Parent = game.GetService("StarterPack");
        var script = Instance.Create("LocalScript");
        script.ScriptSource = """
            local player = game:GetService("Players").LocalPlayer
            local input = game:GetService("UserInputService")
            input.InputBegan:Connect(function(key)
                local humanoid = player.Character.Humanoid
                if key.KeyCode == Enum.KeyCode.One then
                    humanoid:EquipTool(player.Backpack.Tool)
                elseif key.KeyCode == Enum.KeyCode.Two then
                    humanoid:UnequipTools()
                end
            end)
            """;
        var templates = Instance.CreateRuntime("StarterPlayerScripts");
        templates.Parent = game.GetService("StarterPlayer");
        script.Parent = templates;
        using var host = new LocalPlayHost(new(game, []), new MonotonicClock());
        var authority = ((Players)game.GetService("Players")).GetPlayers().Single();
        var input = (UserInputService)host.Game.GetService("UserInputService");
        input.SetKey("1", true, false);
        if (host.Pump() != 0 || authority.Character!.FindFirstChild("Tool") is not Tool
            || host.Player.Character!.FindFirstChild("Tool") is not Tool)
            throw new Exception("A local inventory script must equip the owned tool on both client and authority.");
        input.SetKey("2", true, false);
        if (host.Pump() != 0 || authority.Character!.FindFirstChild("Tool") is not null
            || host.Player.Character!.FindFirstChild("Tool") is not null)
            throw new Exception("A local inventory script must unequip the tool on both client and authority.");
    }
}
