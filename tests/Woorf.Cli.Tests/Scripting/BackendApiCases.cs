static class BackendApiCases
{
    public static IEnumerable<(string Name, string? Source, int Exit, string Output, string Error)> GetCases()
    {
        foreach (var test in GetCoreCases()) yield return test;
        foreach (var test in GetValueCases()) yield return test;
        foreach (var test in BackendDatatypeCases.GetCases()) yield return test;
        foreach (var test in BackendServiceCases.GetCases()) yield return test;
    }

    private static IEnumerable<(string Name, string? Source, int Exit, string Output, string Error)> GetCoreCases()
    {
        yield return ("BrickBattle tool clone alias preserves projectile properties", """
            local pellet = Instance.new("Part")
            pellet.Size = Vector3.new(1, 2, 3)
            local copy = pellet:clone()
            assert(copy ~= pellet and copy.Size == Vector3.new(1, 2, 3))
            """, 0, "", "");
        yield return ("Legacy surface joints respect workspace and imported face tolerances", """
            local m = Instance.new("Model")
            local a = Instance.new("Part",m)
            a.Size = Vector3.new(2,2,2)
            local b = a:Clone()
            b.Parent = m
            b.Position = Vector3.new(0,2.005,0)
            a.TopSurface = Enum.SurfaceType.Weld
            m:MakeJoints()
            assert(not m:FindFirstChildWhichIsA("JointInstance",true))
            m.Parent = workspace
            for _,pair in {{"Weld","Weld"},{"Hinge","Rotate"},{"Motor","RotateV"},{"SteppingMotor","RotateP"}} do
                a.TopSurface = Enum.SurfaceType[pair[1]]
                m:MakeJoints()
                assert(#a:GetJoints() == 1 and a:GetJoints()[1].ClassName == pair[2],pair[1])
                m:BreakJoints()
            end
            a.TopSurface = Enum.SurfaceType.Studs
            b.BottomSurface = Enum.SurfaceType.Studs
            a:MakeJoints()
            assert(#a:GetJoints() == 0)
            b.BottomSurface = Enum.SurfaceType.Universal
            a:MakeJoints()
            assert(a:GetJoints()[1]:IsA("Snap"))
            local clone = m:Clone()
            clone.Parent = workspace
            local copy = clone:FindFirstChildWhichIsA("Snap",true)
            assert(copy.Part0:IsDescendantOf(clone) and copy.Part1:IsDescendantOf(clone))
            assert(not pcall(function() a:MakeJoints({m}) end))
            """, 0, "", "");
        yield return ("Legacy surface joints hold a released structure until broken", """
            local model = Instance.new("Model", workspace)
            local function block(y)
                local p = Instance.new("Part", model)
                p.Size = Vector3.new(2,2,2)
                p.Position = Vector3.new(0,y,0)
                p.Anchored = true
                p.CanCollide = false
                return p
            end
            local a,b,c = block(10),block(12),block(14)
            a.TopSurface = Enum.SurfaceType.Studs
            b.BottomSurface = Enum.SurfaceType.Inlet
            b.TopSurface = Enum.SurfaceType.Weld
            model:MakeJoints()
            assert(model:FindFirstChildWhichIsA("Snap",true), "missing snap")
            model:MakeJoints()
            b.Anchored,c.Anchored = false,false
            task.wait(0.1)
            assert(c.Position.Y == 14)
            assert(c:IsGrounded() and c:GetRootPart() == a and b.AssemblyRootPart == a)
            assert(#b:GetJoints() == 2 and #a:GetConnectedParts() == 1)
            assert(#a:GetConnectedParts(true) == 2)
            local joint = c:GetJoints()[1]
            assert(joint:IsA("Weld") and joint.Active and joint.Enabled)
            assert(joint.Part0.CFrame * joint.C0 == joint.Part1.CFrame * joint.C1)
            joint.Enabled = false
            assert(not joint.Active and #c:GetJoints() == 0)
            joint.Enabled = true
            b:BreakJoints()
            assert(#a:GetJoints() == 0 and #c:GetJoints() == 0)
            task.wait(0.1)
            assert(c.Position.Y < 14)
            """, 0, "", "");
        yield return ("Legacy surface joints filter rotated contacts and respect external joints", """
            local m = Instance.new("Model",workspace)
            local a = Instance.new("Part",m)
            a.Size = Vector3.new(2,2,2)
            a.CFrame = CFrame.Angles(0.2,0.6,0.3)
            local b = a:Clone()
            b.Parent = workspace
            a.RightSurface = Enum.SurfaceType.Glue
            for _,offset in {CFrame.new(2,2,0), CFrame.new(2.1,0,0), CFrame.new(1,0,0)} do
                b.CFrame = a.CFrame * offset
                a:MakeJoints()
                assert(#a:GetJoints() == 0)
            end
            b.CFrame = a.CFrame * CFrame.new(2,0,0)
            a:MakeJoints({})
            assert(#a:GetJoints() == 0)
            a:MakeJoint({b})
            local j = a:GetJoints()[1]
            assert(j:IsA("Glue") and j:IsA("JointInstance"))
            j.Parent = workspace
            m:BreakJoints()
            assert(#b:GetJoints() == 0)
            """, 0, "", "");
        yield return ("BrickBattle tool MakeJoints is callable on a wall part", """
            local part = Instance.new("Part", workspace)
            part:MakeJoints()
            assert(part.Parent == workspace)
            """, 0, "", "");
        yield return ("BrickBattle tool imported Terrain exposes an identity frame", """
            local terrain = Instance.new("Folder", workspace)
            terrain.Name = "Terrain"
            assert(terrain.CFrame == CFrame.identity)
            assert(not pcall(function() return Instance.new("Folder").CFrame end))
            """, 0, "", "");
        yield return ("restricts RemoteFunction public members to its own API", """
            local remote = Instance.new("RemoteFunction")
            assert(remote:IsA("Instance") and not remote:IsA("RemoteEvent"))
            for _, member in {"FireServer", "FireClient", "FireAllClients", "OnServerEvent", "OnClientEvent"} do
                assert(not pcall(function() return remote[member] end), member)
            end
            print("ok")
            """, 0, "ok\n", "");
        yield return ("warn writes its arguments to stderr", "warn('backend warning', 7)", 0, "", "backend warning\t7");
        yield return ("legacy client scripts can read a mouse and control lighting time", """
            local player = Instance.new("Player")
            local mouse = player:GetMouse()
            mouse.Icon = "rbxassetid://123"
            assert(mouse.Icon == "rbxassetid://123")
            assert(mouse.Hit.p == mouse.Hit.Position)
            local lighting = game:GetService("Lighting")
            local changes = 0
            lighting:GetPropertyChangedSignal("ClockTime"):Connect(function() changes += 1 end)
            lighting.ClockTime = 14.5
            assert(lighting.ClockTime == 14.5 and changes == 1)
            print("ok")
            """, 0, "ok\n", "");
        yield return ("stores attributes with change notifications independent clone state and validation", """
            local folder = Instance.new("Folder")
            local changed = 0
            folder:GetAttributeChangedSignal("Coins"):Connect(function() changed += 1 end)
            folder:SetAttribute("Coins", 10); folder:SetAttribute("Coins", 10)
            assert(changed == 1 and folder:GetAttribute("Coins") == 10)
            local attributes = folder:GetAttributes(); attributes.Coins = 99
            assert(folder:GetAttribute("Coins") == 10)
            local clone = folder:Clone(); clone:SetAttribute("Coins", 20)
            assert(folder:GetAttribute("Coins") == 10 and clone:GetAttribute("Coins") == 20)
            assert(not pcall(function() folder:SetAttribute("Invalid Name", 1) end))
            assert(not pcall(function() folder:SetAttribute("Table", {}) end))
            assert(not pcall(function() folder:SetAttribute("Callback", function() end) end))
            folder:SetAttribute("Coins", nil)
            assert(changed == 2 and folder:GetAttribute("Coins") == nil)
            print("ok")
            """, 0, "ok\n", "");
        yield return ("tracks collection membership through tags clone and destruction", """
            local tags = game:GetService("CollectionService")
            local added, removed = 0, 0
            tags:GetInstanceAddedSignal("Active"):Connect(function()
                added += 1
                tags:GetInstanceAddedSignal("Nested"):Connect(function() end)
            end)
            tags:GetInstanceRemovedSignal("Active"):Connect(function() removed += 1 end)
            local folder = Instance.new("Folder", workspace)
            tags:AddTag(folder, "Active"); tags:AddTag(folder, "Active")
            assert(added == 1 and folder:HasTag("Active") and tags:HasTag(folder, "Active"))
            assert(#tags:GetTagged("Active") == 1 and #folder:GetTags() == 1 and #tags:GetAllTags() == 1 and tags:GetAllTags()[1] == "Active")
            local clone = folder:Clone(); assert(clone:HasTag("Active"))
            tags:RemoveTag(folder, "Active"); assert(removed == 1)
            tags:AddTag(folder, "Active"); folder:Destroy()
            assert(removed == 2 and #tags:GetTagged("Active") == 0 and #tags:GetAllTags() == 0)
            print("ok")
            """, 0, "ok\n", "");
    }

    private static IEnumerable<(string Name, string? Source, int Exit, string Output, string Error)> GetValueCases()
    {
        yield return ("ValueObjects publish values and preserve independent clone state", """
            local coins = Instance.new("IntValue")
            assert(coins:IsA("ValueBase") and coins.Value == 0)
            local received
            coins.Changed:Connect(function(value) received = value end)
            coins.Value = 42
            assert(received == 42 and coins.Value == 42)
            local clone = coins:Clone(); clone.Value = 5
            assert(coins.Value == 42 and clone.Value == 5)
            assert(not pcall(function() coins.Value = "bad" end))
            local flag = Instance.new("BoolValue"); flag.Value = true; assert(flag.Value)
            local text = Instance.new("StringValue"); text.Value = "text"; assert(text.Value == "text")
            local number = Instance.new("NumberValue"); number.Value = 1.5; assert(number.Value == 1.5)
            local object = Instance.new("ObjectValue"); object.Value = coins; assert(object.Value == coins)
            print("ok")
            """, 0, "ok\n", "");
        yield return ("imported BrickBattle primitives support teams spawns joints and messages", """
            local team = Instance.new("Team")
            assert(team.AutoAssignable == true)
            team.AutoAssignable = false
            assert(team.AutoAssignable == false)
            local spawn = Instance.new("SpawnLocation")
            assert(spawn:IsA("Part") and spawn:IsA("BasePart"))
            assert(spawn.Neutral == true and spawn.Enabled == true)
            spawn.TeamColor = BrickColor.new(21)
            spawn.Neutral = false
            local clone = spawn:Clone()
            assert(clone.TeamColor == BrickColor.new(21) and clone.Neutral == false)
            local model = Instance.new("Model")
            model:MakeJoints()
            model:BreakJoints()
            local message = Instance.new("Message")
            message.Text = "Round over"
            assert(message.Text == "Round over")
            local field = Instance.new("ForceField")
            field.Visible = false
            assert(field.Visible == false)
            local humanoid = Instance.new("Humanoid")
            local isJumping = nil
            humanoid.Jumping:Connect(function(value) isJumping = value end)
            humanoid.Jump = true
            assert(isJumping == nil)
            print("ok")
            """, 0, "ok\n", "");
        yield return ("legacy effect tool and part members used by imported places work", """
            local player = Instance.new("Player")
            assert(player:DistanceFromCharacter(Vector3.new(0, 0, 0)) == 0)
            local sound = Instance.new("Sound")
            sound.SoundId = "rbxasset://sounds/x.wav"
            sound.PlaybackSpeed = 1.2
            sound.PlayOnRemove = true
            sound:Play()
            assert(sound.Playing == true)
            sound:Stop()
            assert(sound.Playing == false)
            local trail = Instance.new("Trail")
            trail.Enabled = true
            trail.Color = ColorSequence.new(Color3.new(1, 0, 0))
            assert(trail.Enabled and trail.Color ~= nil)
            local attachment = Instance.new("Attachment")
            attachment.CFrame = CFrame.new(1, 2, 3)
            assert(attachment.Position == Vector3.new(1, 2, 3))
            trail.FaceCamera = true
            trail.Attachment0 = attachment
            assert(trail.FaceCamera and trail.Attachment0 == attachment)
            Instance.new("Fire", attachment)
            local sweep = Instance.new("BodyVelocity")
            sweep.velocity = Vector3.new(1, 2, 3)
            sweep.maxForce = Vector3.new(4, 5, 6)
            sweep.P = 12500
            assert(sweep.Velocity == Vector3.new(1, 2, 3) and sweep.MaxForce == Vector3.new(4, 5, 6))
            local explosion = Instance.new("Explosion")
            explosion.BlastRadius = 4
            explosion.BlastPressure = 0
            explosion.DestroyJointRadiusPercent = 0
            explosion.Visible = false
            explosion.Position = Vector3.new(0, 0, 0)
            explosion.Hit:Connect(function() end)
            explosion.Parent = workspace
            local particle = Instance.new("ParticleEmitter")
            particle.Rate = 5
            particle.Transparency = NumberSequence.new(0.5)
            particle.Enabled = false
            assert(particle.Rate == 5 and particle.Enabled == false)
            local part = Instance.new("Part")
            part.Velocity = Vector3.new(0, 5, 0)
            part.RotVelocity = Vector3.new(0, 1, 0)
            part.Transparency = 0.5
            part.Material = Enum.Material.Neon
            assert(part.AssemblyLinearVelocity.Y == 5 and part.AssemblyAngularVelocity.Y == 1)
            assert(part.Transparency == 0.5 and part.Material == Enum.Material.Neon)
            part:SetNetworkOwner(player)
            assert(part:GetNetworkOwner() == player)
            local tool = Instance.new("Tool")
            tool.GripForward = Vector3.new(-1, 0, 0)
            tool.GripRight = Vector3.new(0, 1, 0)
            tool.GripUp = Vector3.new(0, 0, 1)
            assert(tool.GripForward == Vector3.new(-1, 0, 0) and tool.GripUp == Vector3.new(0, 0, 1))
            print("ok")
            """, 0, "ok\n", "");
        yield return ("BindableEvent preserves complete tuples and independent cloned signals", """
            local event = Instance.new("BindableEvent")
            local count = 0
            event.Event:Connect(function(...)
                local args = table.pack(...)
                assert(args.n == 3 and args[1] == "hello" and args[2] == 2 and args[3] == nil)
                count += 1
            end)
            event:Fire("hello", 2, nil)
            event:Clone():Fire("hello", 2, nil)
            assert(count == 1)
            print("ok")
            """, 0, "ok\n", "");
    }
}
