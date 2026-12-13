using Woorf.Engine.Characters;
using Woorf.Engine.DataModel;
using Woorf.Engine.Datatypes;
using Woorf.Engine.Physics;
using Woorf.Engine.Projects;

static class CharacterCompatibilityTests
{
    internal static int Run()
    {
        var failures = 0;
        foreach (var check in new Action[]
        {
            SpawnUsesEligiblePad,
            SpawnUsesFallbackWhenNoPadIsEligible,
            ImportedTeamPadDoesNotBecomeAnUnrestrictedFallback,
            ForceFieldBlocksTakeDamage,
            RootForceFieldBlocksTakeDamage,
            AncestorForceFieldBlocksTakeDamage,
            WorkspaceForceFieldDoesNotBlockTakeDamage,
            JumpingWaitsForMovement,
            JumpingTracksAscent,
            JumpingIgnoresAirborneRequests,
        })
        {
            try { check(); Console.WriteLine($"PASS {check.Method.Name}"); }
            catch (Exception error) { failures++; Console.Error.WriteLine($"FAIL {check.Method.Name}: {error.Message}"); }
        }
        return failures;
    }

    private static void SpawnUsesEligiblePad()
    {
        var game = new DataModel();
        var workspace = (Workspace)game.Workspace;
        using var physics = new PhysicsWorld(workspace, 0);
        using var world = new CharacterWorld(game, physics, 0);
        var team = new Team { TeamColor = new(21), Parent = game.GetService("Teams") };
        var disabled = new SpawnLocation { Enabled = false, Position = new(10, 0, 0), Parent = workspace };
        var wrongTeam = new SpawnLocation { Neutral = false, TeamColor = new(23), Position = new(20, 0, 0), Parent = workspace };
        var folder = Instance.Create("Folder");
        folder.Parent = workspace;
        var teamPad = new SpawnLocation
        {
            Neutral = false, TeamColor = new(21), Size = new(4, 2, 4), Position = new(30, 4, 0), Parent = folder,
        };
        var neutralPad = new SpawnLocation { Size = new(4, 2, 4), Position = new(40, 4, 0), Parent = workspace };
        var player = new Player(1) { Parent = game.GetService("Players"), Team = team };
        world.LoadCharacter(player);
        Require(player.Character?.PrimaryPart?.Position == new Vector3(30, 8, 0), "The player did not spawn above the matching team pad.");
        player.Team = null;
        player.SetNeutralTeamColor(new(21));
        world.LoadCharacter(player);
        Require(player.Character?.PrimaryPart?.Position == new Vector3(40, 8, 0), "The neutral player did not spawn above the neutral pad.");
    }

    private static void SpawnUsesFallbackWhenNoPadIsEligible()
    {
        var game = new DataModel();
        var workspace = (Workspace)game.Workspace;
        using var physics = new PhysicsWorld(workspace, 0);
        using var world = new CharacterWorld(game, physics, 0);
        var disabled = new SpawnLocation { Enabled = false, Position = new(10, 0, 0), Parent = workspace };
        var player = new Player(2) { Parent = game.GetService("Players") };
        world.LoadCharacter(player);
        Require(player.Character?.PrimaryPart?.Position == new Vector3(4, 6, 0), "The default spawn position or player offset changed.");
        workspace.SetAttribute("CharacterSpawn", new Vector3(10, 20, 30));
        world.LoadCharacter(player);
        Require(player.Character?.PrimaryPart?.Position == new Vector3(14, 20, 30), "The explicit fallback position was ignored.");
    }

    private static void ForceFieldBlocksTakeDamage()
    {
        var character = (Model)Instance.Create("Model");
        var humanoid = new Humanoid { Parent = character };
        var field = new ForceField { Name = "Shield", Visible = false, Parent = character };
        humanoid.TakeDamage(25);
        Require(humanoid.Health == 100, "TakeDamage bypassed the character's invisible ForceField.");
        humanoid.Health = 80;
        Require(humanoid.Health == 80, "ForceField intercepted a direct Health assignment.");
        field.Destroy();
        humanoid.TakeDamage(25);
        Require(humanoid.Health == 55, "Damage remained blocked after the ForceField was removed.");
    }

    private static void ImportedTeamPadDoesNotBecomeAnUnrestrictedFallback()
    {
        var directory = Path.Combine(".local", "character-import-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var input = Path.Combine(directory, "TeamSpawn.rbxlx");
        var output = Path.Combine(directory, "project");
        File.WriteAllText(input, """
            <roblox version="4">
              <Item class="Workspace"><Item class="SpawnLocation">
                <Properties><bool name="Neutral">false</bool><int name="TeamColor">21</int></Properties>
              </Item></Item>
            </roblox>
            """);
        RobloxPlaceImporter.ImportXml(input, output);
        var game = ProjectLoader.Load(output).Game;
        using var physics = new PhysicsWorld((Workspace)game.Workspace, 0);
        using var world = new CharacterWorld(game, physics, 0);
        var player = new Player(1) { Parent = game.GetService("Players") };
        world.LoadCharacter(player);
        Require(player.Character?.PrimaryPart?.Position == new Vector3(0, 6, 0),
            "The importer made a team pad available to a neutral player.");
    }

    private static void RootForceFieldBlocksTakeDamage()
    {
        var character = (Model)Instance.Create("Model");
        var root = (Part)Instance.Create("Part");
        root.Name = "HumanoidRootPart";
        root.Parent = character;
        var humanoid = new Humanoid { Parent = character };
        var field = new ForceField { Parent = root };
        humanoid.TakeDamage(25);
        Require(humanoid.Health == 100, "TakeDamage bypassed the root part's ForceField.");
    }

    private static void AncestorForceFieldBlocksTakeDamage()
    {
        var ancestor = Instance.Create("Folder");
        var character = Instance.Create("Model");
        character.Parent = ancestor;
        var humanoid = new Humanoid { Parent = character };
        var field = new ForceField { Parent = ancestor };
        humanoid.TakeDamage(25);
        Require(humanoid.Health == 100, "TakeDamage bypassed the ancestor's ForceField.");
    }

    private static void WorkspaceForceFieldDoesNotBlockTakeDamage()
    {
        var workspace = new DataModel().Workspace;
        var character = Instance.Create("Model");
        character.Parent = workspace;
        var humanoid = new Humanoid { Parent = character };
        var field = new ForceField { Parent = workspace };
        humanoid.TakeDamage(25);
        Require(humanoid.Health == 75, "A Workspace ForceField protected an unrelated character.");
    }

    private static void JumpingWaitsForMovement()
    {
        using var scene = new JumpScene();
        scene.Advance(3);
        scene.Humanoid.Jump = true;
        Require(scene.Transitions.Count == 0, "Jumping fired before movement processed the request.");
    }

    private static void JumpingTracksAscent()
    {
        using var scene = new JumpScene();
        scene.Advance(3);
        scene.Humanoid.Jump = true;
        scene.Advance(5);
        Require(scene.Transitions.SequenceEqual(new[] { true }), "The accepted jump did not emit a single true transition.");
        scene.Advance(130);
        Require(scene.Root.Position.Y > 5, "The character should still be airborne during descent.");
        Require(scene.Transitions.SequenceEqual(new[] { true, false }), "Jumping did not end as the character started descending.");
        scene.Advance(160);
        Require(scene.Transitions.SequenceEqual(new[] { true, false }), "Landing duplicated the end transition.");
    }

    private static void JumpingIgnoresAirborneRequests()
    {
        using var scene = new JumpScene();
        scene.Root.Position = new(0, 12, 0);
        scene.Advance(5);
        scene.Humanoid.Jump = true;
        scene.Advance(180);
        Require(scene.Transitions.Count == 0, "An airborne request emitted a Jumping transition.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private sealed class JumpScene : IDisposable
    {
        private readonly PhysicsWorld world;
        private readonly CharacterController controller;
        private int step;
        internal readonly Part Root;
        internal readonly Humanoid Humanoid = new();
        internal readonly List<bool> Transitions = [];

        internal JumpScene()
        {
            var workspace = (Workspace)new DataModel().Workspace;
            workspace.Gravity = 50;
            var floor = (Part)Instance.Create("Part");
            floor.Size = new(40, 2, 40);
            floor.Position = new(0, -1, 0);
            floor.Anchored = true;
            floor.Parent = workspace;
            Root = (Part)Instance.Create("Part");
            Root.Size = new(2, 4, 2);
            Root.Position = new(0, 2, 0);
            Root.Parent = workspace;
            world = new PhysicsWorld(workspace, 0);
            controller = new CharacterController(world, Root, Humanoid);
            Humanoid.Jumping.Connect(args => Transitions.Add((bool)args[0]!));
        }

        internal void Advance(int count)
        {
            for (var index = 0; index < count; index++) world.Advance(++step / 120d);
        }

        public void Dispose()
        {
            controller.Dispose();
            world.Dispose();
        }
    }
}
