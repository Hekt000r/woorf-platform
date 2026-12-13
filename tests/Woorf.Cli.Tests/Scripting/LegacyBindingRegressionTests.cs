using Woorf.Engine.DataModel;
using Woorf.Engine.Projects;
using Woorf.Engine.Scheduling;
using Woorf.Engine.Scripting;

internal static class LegacyBindingRegressionTests
{
    internal static int Run()
    {
        var failures = RunScript(new DataModel(), "legacy grip vectors update Tool.Grip", """
            local tool = Instance.new("Tool")
            tool.Grip = CFrame.new(2, 3, 4)
            tool.GripForward = Vector3.new(-1, 0, 0)
            assert(tool.Grip.LookVector == Vector3.new(-1, 0, 0), "GripForward did not update Grip")
            tool.GripRight = Vector3.new(0, 0, -1)
            assert(tool.Grip.RightVector == Vector3.new(0, 0, -1), "GripRight did not update Grip")
            tool.GripUp = Vector3.new(0, -1, 0)
            assert(tool.Grip.UpVector == Vector3.new(0, -1, 0), "GripUp did not update Grip")
            assert(tool.Grip.Position == Vector3.new(2, 3, 4))
            tool.Grip = CFrame.new()
            assert(tool.GripForward == Vector3.new(0, 0, -1))
            assert(tool.GripRight == Vector3.new(1, 0, 0))
            assert(tool.GripUp == Vector3.new(0, 1, 0))
            """);
        failures += RunScript(new DataModel(), "legacy instance methods respect receivers", """
            local folder = Instance.new("Folder")
            local model = Instance.new("Model")
            local part = Instance.new("Part")
            for _, name in {"MakeJoints", "BreakJoints", "SetNetworkOwner", "GetNetworkOwner"} do
                local child = Instance.new("Folder", folder)
                child.Name = name
                assert(folder[name] == child, name .. " shadows the Folder child")
            end
            model:MakeJoints()
            model:BreakJoints()
            part:BreakJoints()
            assert(part:GetNetworkOwner() == nil)
            part:SetNetworkOwner(nil)
            """);
        failures += RunScript(new DataModel(), "particle speed accepts a NumberRange in Luau", """
            local emitter = Instance.new("ParticleEmitter")
            assert(NumberRange ~= nil, "NumberRange constructor is missing")
            assert(emitter.Speed == NumberRange.new(5))
            emitter.Speed = NumberRange.new(-2.5, 19.75)
            assert(typeof(emitter.Speed) == "NumberRange")
            assert(emitter.Speed.Min == -2.5 and emitter.Speed.Max == 19.75)
            assert(emitter:Clone().Speed == NumberRange.new(-2.5, 19.75))
            assert(not pcall(function() emitter.Speed = 7 end))
            """);
        return failures + CheckImportedRange() == 0 ? 0 : 1;
    }

    private static int CheckImportedRange()
    {
        var directory = Directory.CreateTempSubdirectory("woorf-particle-speed-");
        try
        {
            var input = Path.Combine(directory.FullName, "Speed.rbxlx");
            var output = Path.Combine(directory.FullName, "Project");
            File.WriteAllText(input, """
                <roblox version="4"><Item class="Workspace" referent="workspace">
                  <Item class="ParticleEmitter" referent="emitter"><Properties>
                    <string name="Name">ImportedEmitter</string>
                    <NumberRange name="Speed">-3.25 17.5 </NumberRange>
                  </Properties></Item>
                </Item></roblox>
                """);
            RobloxPlaceImporter.Import(input, output);
            return RunScript(ProjectLoader.Load(output).Game, "particle speed survives Roblox XML import", """
                local speed = workspace.ImportedEmitter.Speed
                assert(typeof(speed) == "NumberRange", "Imported speed did not load as a range")
                assert(speed.Min == -3.25 and speed.Max == 17.5, "Imported speed endpoints were lost")
                """);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private static int RunScript(DataModel game, string name, string source)
    {
        using var session = new LuauSession(game, new MonotonicClock());
        var status = session.Execute(source, name);
        Console.WriteLine($"{(status == 0 ? "PASS" : "FAIL")} {name}");
        return status == 0 ? 0 : 1;
    }
}
