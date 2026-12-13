static class CharacterBindingCases
{
    internal static IEnumerable<(string Name, string? Source, int Exit, string Output, string Error)> GetCases()
    {
        yield return ("legacy import finds a torso that follows character movement", """
            local p = Instance.new("Player", game:GetService("Players"))
            p:LoadCharacter()
            local model = p.Character
            local torso = model:FindFirstChild("Torso")
            assert(torso and torso:IsA("BasePart") and not torso.CanCollide)
            model.PrimaryPart.Position = Vector3.new(10, 20, 30)
            assert(torso.Position == Vector3.new(10, 20, 30))
            """, 0, "", "");
        yield return ("legacy import moves models by their primary part", """
            local model = Instance.new("Model")
            local root = Instance.new("Part", model)
            model.PrimaryPart = root
            local part = Instance.new("Part", model)
            part.Position = Vector3.new(0, 2, 0)
            assert(select("#", model:MoveTo(Vector3.new(-20, 47, 10))) == 0)
            assert(root.Position == Vector3.new(-20, 47, 10))
            assert(part.Position == Vector3.new(-20, 49, 10))
            assert(not pcall(function() model:MoveTo(1) end))
            """, 0, "", "");
        yield return ("legacy import keeps numeric scores per player across respawns", """
            local players = game:GetService("Players")
            local p = Instance.new("Player", players)
            local other = Instance.new("Player", players)
            assert(p.DataReady == true)
            assert(not pcall(function() p.DataReady = false end))
            p.CharacterAdded:Connect(function()
                if p.DataReady then p:SaveNumber("Streak", 0) end
            end)
            p:LoadCharacter()
            assert(select("#", p:SaveNumber("Streak", 3)) == 0)
            assert(p:LoadNumber("Streak") == 3 and other:LoadNumber("Streak") == 0)
            p:saveNumber("Total", 4.5)
            assert(not pcall(function() p:SaveNumber("Total", false) end))
            p:LoadCharacter()
            assert(p:loadNumber("Total") == 4.5 and p:LoadNumber("Streak") == 0)
            """, 0, "", "");
        yield return ("character bindings validate movement properties and direction", """
            local h = Instance.new("Humanoid")
            assert(h.WalkSpeed == 16 and h.JumpPower == 50 and h.MoveDirection == Vector3.zero)
            h.WalkSpeed = 12; h.JumpPower = 35; h.Jump = true
            h:Move(Vector3.new(3,5,4))
            assert(math.abs(h.MoveDirection.Magnitude - 1) < 1e-5 and h.MoveDirection.Y == 0)
            assert(h.Jump and h.WalkSpeed == 12 and h.JumpPower == 35)
            for _, key in {"WalkSpeed", "JumpPower"} do
                assert(not pcall(function() h[key] = -1 end))
                assert(not pcall(function() h[key] = 0/0 end))
            end
            assert(not pcall(function() h.Jump = 1 end))
            assert(not pcall(function() h:Move(Vector3.one, true) end))
            assert(not pcall(function() h.MoveDirection = Vector3.one end))
            """, 0, "", "");
        yield return ("character bindings spawn walk die respawn and clean up on player removal", """
            local floor = Instance.new("Part", workspace)
            floor.Anchored = true; floor.Size = Vector3.new(100,2,100); floor.Position = Vector3.new(0,-1,0)
            local players = game:GetService("Players")
            assert(not players.CharacterAutoLoads)
            players.RespawnTime = 0.05
            local p = Instance.new("Player", players)
            assert(p.Character == nil)
            local adds, removes = 0, 0
            p.CharacterAdded:Connect(function(character) assert(p.Character == character) adds += 1 end)
            p.CharacterRemoving:Connect(function(character) assert(p.Character == character) removes += 1 end)
            p:LoadCharacter()
            local first = p.Character
            assert(first.Parent == workspace and first.HumanoidRootPart == first.PrimaryPart and adds == 1)
            local start = first.PrimaryPart.Position
            first.Humanoid:Move(Vector3.xAxis)
            task.wait(0.12)
            assert(first.PrimaryPart.Position.X > start.X + 0.5)
            players.CharacterAutoLoads = true
            first.Humanoid.Health = 0
            task.wait(0.15)
            assert(p.Character ~= first and adds == 2 and removes == 1 and first.Parent == nil)
            local second = p.Character
            p:Destroy()
            task.wait(0.02)
            assert(second.Parent == nil)
            """, 0, "", "");
    }
}
