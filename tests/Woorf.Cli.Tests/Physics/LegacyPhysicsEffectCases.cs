static class LegacyPhysicsEffectCases
{
    internal static IEnumerable<(string Name, string? Source, int Exit, string Output, string Error)> GetCases()
    {
        yield return ("legacy physics BodyVelocity propels its parent within force limits", """
            workspace.Gravity = 0
            local part = Instance.new("Part", workspace)
            part.Size = Vector3.one
            part.CustomPhysicalProperties = PhysicalProperties.new(1, 0, 0)
            local mover = Instance.new("BodyVelocity")
            mover.Velocity = Vector3.new(10, 10, 0)
            mover.MaxForce = Vector3.new(5, 0, 0)
            mover.P = 100
            mover.Parent = part
            task.wait(0.2)
            local speed = part.AssemblyLinearVelocity
            assert(speed.X > 0.5 and speed.X < 2, "BodyVelocity did not apply bounded force")
            assert(speed.Y == 0, "BodyVelocity ignored the Y force limit")
            mover.Parent = nil
            task.wait(0.1)
            assert(part.AssemblyLinearVelocity == speed, "detached BodyVelocity still applied force")
            print("propelled")
            """, 0, "propelled\n", "");
        yield return ("BodyVelocity holds an oblique Studio trajectory without oscillating or dropping", """
            workspace.Gravity = 196.2
            local part = Instance.new("Part", workspace)
            part.Size = Vector3.new(1, 1, 4)
            local mover = Instance.new("BodyVelocity", part)
            mover.P = 12500
            mover.MaxForce = Vector3.new(5000, 5000, 5000)
            mover.Velocity = Vector3.new(-38.4428, 14.6555, 43.6734)
            task.wait(0.2)
            assert((part.AssemblyLinearVelocity - mover.Velocity).Magnitude < 0.01, tostring(part.AssemblyLinearVelocity))
            task.wait(0.1)
            assert((part.AssemblyLinearVelocity - mover.Velocity).Magnitude < 0.01)
            """, 0, "", "");
        yield return ("legacy physics Explosion reports nearby parts at zero blast pressure", """
            local group = Instance.new("Folder")
            local near = Instance.new("Part", group)
            near.Position = Vector3.new(3, 0, 0)
            near.Anchored = true
            local far = Instance.new("Part", workspace)
            far.Position = Vector3.new(20, 0, 0)
            far.Anchored = true
            local explosion = Instance.new("Explosion", group)
            explosion.BlastRadius = 5
            explosion.BlastPressure = 0
            local hits = {}
            explosion.Hit:Connect(function(part, distance)
                table.insert(hits, {part, distance})
            end)
            assert(#hits == 0)
            group.Parent = workspace
            task.wait()
            assert(#hits == 1, "Explosion did not report exactly one nearby part")
            assert(hits[1][1] == near and hits[1][2] == 3, "Explosion reported the wrong hit")
            group.Parent = nil
            group.Parent = workspace
            task.wait()
            assert(#hits == 1, "Explosion detonated again after reparenting")
            print("hit")
            """, 0, "hit\n", "");
        yield return ("Explosion pushes an unanchored part with no Hit listeners", """
            local part = Instance.new("Part", workspace)
            part.Position = Vector3.new(3, 0, 0)
            local explosion = Instance.new("Explosion")
            explosion.DestroyJointRadiusPercent = 0
            explosion.Parent = workspace
            assert(part.AssemblyLinearVelocity.X > 0, "blast did not push the part away")
            """, 0, "", "");
        yield return ("Explosion hits parts that partly overlap its radius", """
            local part = Instance.new("Part", workspace)
            part.Position = Vector3.new(6, 0, 0)
            part.Size = Vector3.new(4, 2, 2)
            local explosion = Instance.new("Explosion")
            explosion.BlastRadius = 5
            explosion.BlastPressure = 0
            local hit
            explosion.Hit:Connect(function(target) hit = target end)
            explosion.Parent = workspace
            task.wait()
            assert(hit == part, "blast missed the overlapping part")
            """, 0, "", "");
        yield return ("Explosion matches Studio box speed and spin across sizes and densities", """
            local function probe(size, position, density)
                local p = Instance.new("Part", workspace)
                p.Size, p.Position = size, position
                p.CustomPhysicalProperties = PhysicalProperties.new(density, 0.3, 0.5)
                return p
            end
            local long = Vector3.new(2, 9.6, 12)
            local side = probe(long, Vector3.new(10, 0, 0), 0.7)
            local endOn = probe(long, Vector3.new(0, 0, 10), 0.7)
            local dense = probe(long, Vector3.new(-10, 0, 0), 1.4)
            local short = probe(Vector3.new(2, 9.6, 4), Vector3.new(0, 0, -10), 0.7)
            local e = Instance.new("Explosion")
            e.BlastRadius = 12
            e.Parent = workspace
            assert(math.abs(side.AssemblyLinearVelocity.X - 40.8193) < 0.01)
            assert(math.abs(side.AssemblyAngularVelocity.X - 8.0221) < 0.05)
            assert(math.abs(endOn.AssemblyAngularVelocity.Z - 19.7015) < 0.05)
            assert(math.abs(dense.AssemblyLinearVelocity.X + 20.4088) < 0.01)
            assert(math.abs(short.AssemblyLinearVelocity.Z + 57.1905) < 0.01)
            """, 0, "", "");
        yield return ("Explosion at bomb pressure adds Studio impulse to a moving wall brick", """
            local brick = Instance.new("Part", workspace)
            brick.Size = Vector3.new(2, 9.6, 12)
            brick.Position = Vector3.new(0, 0, -15)
            brick.AssemblyLinearVelocity = Vector3.new(0, 0, 10)
            local e = Instance.new("Explosion")
            e.BlastRadius = 12
            e.BlastPressure = 1000000
            e.Parent = workspace
            assert(math.abs(brick.AssemblyLinearVelocity.Z + 71.6291) < 0.02)
            assert(math.abs(brick.AssemblyAngularVelocity.Z + 39.327) < 0.2)
            """, 0, "", "");
        yield return ("Explosion excludes oversized and nonqueryable parts but breaks small anchored links", """
            local function anchor(size)
                local p = Instance.new("Part", workspace)
                p.Size, p.Anchored = size, true
                return p
            end
            local boundary = anchor(Vector3.new(4, 8, 8))
            local hidden = anchor(Vector3.one)
            hidden.CanCollide, hidden.CanQuery = false, false
            local small = anchor(Vector3.new(2, 2, 2))
            local far = Instance.new("Part", workspace)
            far.Position = Vector3.new(8, 0, 0)
            local joint = Instance.new("Snap", small)
            joint.Part0, joint.Part1 = small, far
            local e = Instance.new("Explosion")
            e.BlastRadius = 3
            local hits = {}
            e.Hit:Connect(function(p) hits[p] = true end)
            e.Parent = workspace
            task.wait()
            assert(hits[small] and not hits[boundary] and not hits[hidden])
            assert(joint.Parent == nil)
            """, 0, "", "");
        yield return ("Explosion preserves resting velocity of an intact anchored assembly", """
            local anchor = Instance.new("Part", workspace)
            anchor.Anchored = true
            anchor.Position = Vector3.new(12, 0, 0)
            local link = Instance.new("Part", workspace)
            link.Position = Vector3.new(8, 0, 0)
            local deck = Instance.new("Part", workspace)
            deck.Position = Vector3.new(3, 0, 0)
            local first = Instance.new("Weld", link)
            first.Part0, first.Part1 = anchor, link
            local second = Instance.new("Weld", deck)
            second.Part0, second.Part1 = link, deck
            local explosion = Instance.new("Explosion")
            explosion.DestroyJointRadiusPercent = 0
            explosion.Parent = workspace
            assert(deck.AssemblyLinearVelocity == Vector3.zero, "blast imparted velocity to the welded deck")
            """, 0, "", "");
    }
}
