using Woorf.Engine.DataModel;
using Woorf.Engine.Physics;
using Woorf.Engine.Datatypes;

static class PhysicsIsolationTests
{
    internal static int Run()
    {
        try
        {
            var game = new DataModel(); var workspace = (Workspace)game.Workspace;
            workspace.Gravity = 60;
            var local = (Part)Instance.Create("Part"); local.Size = new(2, 2, 2); local.Position = new(0, 10, 0); local.Parent = workspace;
            var distant = (Part)Instance.Create("Part"); distant.Size = new(2, 2, 2);
            distant.Position = new(1000, -1000, 0); distant.AssemblyLinearVelocity = new(0, -6000, 0); distant.Parent = workspace;
            using var world = new PhysicsWorld(workspace, 0);
            world.Advance(1d / 120);
            if (MathF.Abs(local.Position.Y - 9.995833f) > 0.00001f)
                throw new Exception("A distant falling body changed local fixed-step integration by imposing its collision subdivisions.");
            if (distant.Position.Y > -1049) throw new Exception("Isolated bodies must still simulate gravity and velocity.");
            CheckDetachedWeld();
            CheckMemberCollision();
            CheckGravityReversal();
            CheckStaticCandidates();
            CheckAnchoredAssemblyAllocations();
            CheckDebrisFrameAllocations();
            CheckFallHeight();
            Console.WriteLine("PASS distant fast bodies do not impose collision subdivisions on unrelated physics");
            return 0;
        }
        catch (Exception error) { Console.Error.WriteLine("FAIL physics isolation: " + error.Message); return 1; }
    }

    private static void CheckDetachedWeld()
    {
        var workspace = (Workspace)new DataModel().Workspace;
        workspace.Gravity = 0;
        var left = new Part { Position = new(-3, 10, 0), Parent = workspace };
        var right = new Part { Position = new(3, 10, 0), Parent = workspace };
        var weld = (RigidJoint)Instance.Create("Weld");
        weld.Part0 = left; weld.Part1 = right; weld.Parent = left;
        left.AssemblyLinearVelocity = new(-10, 0, 0);
        using var world = new PhysicsWorld(workspace, 0);
        world.Advance(0.1);
        if (MathF.Abs((right.Position - left.Position).Magnitude - 6) > 0.001f || right.Position.X >= 2.9f)
            throw new Exception("A detached weld must carry both members with their separation intact.");
        right.AssemblyAngularVelocity = new(0, 2, 0);
        right.AssemblyLinearVelocity = new(1, 0, 0);
        world.Advance(0.15);
        if ((left.AssemblyLinearVelocity - new Vector3(1, 0, 0)).Magnitude > 0.001f ||
            (left.AssemblyAngularVelocity - new Vector3(0, 2, 0)).Magnitude > 0.001f ||
            MathF.Abs(right.Position.Z - left.Position.Z) < 0.3f)
            throw new Exception("A velocity edit on one member must translate and rotate the whole welded assembly.");
        weld.Destroy();
        right.AssemblyLinearVelocity = new(12, 0, 0);
        world.Advance(0.3);
        if ((right.Position - left.Position).Magnitude < 7)
            throw new Exception("A broken weld must release its members.");
    }

    private static void CheckMemberCollision()
    {
        var workspace = (Workspace)new DataModel().Workspace;
        workspace.Gravity = 0;
        var left = new Part { Size = new(2, 2, 2), Position = new(-3, 10, 0), Parent = workspace };
        var right = new Part { Size = new(2, 2, 2), Position = new(3, 10, 0), Parent = workspace };
        var weld = (RigidJoint)Instance.Create("Snap");
        weld.Part0 = left; weld.Part1 = right; weld.Parent = left;
        _ = new Part { Size = new(1, 20, 20), Position = new(6, 10, 0), Anchored = true, Parent = workspace };
        left.AssemblyLinearVelocity = right.AssemblyLinearVelocity = new(20, 0, 0);
        using var world = new PhysicsWorld(workspace, 0);
        world.Advance(0.2);
        if (right.Position.X > 4.51f || left.AssemblyLinearVelocity.X >= 1 ||
            MathF.Abs((right.Position - left.Position).Magnitude - 6) > 0.001f)
            throw new Exception("A wall striking the outer member must stop the welded body at that member's surface.");
    }

    private static void CheckFallHeight()
    {
        var workspace = (Workspace)new DataModel().Workspace;
        workspace.FallenPartsDestroyHeight = -20;
        workspace.FallHeightEnabled = false;
        var tower = new Model { Parent = workspace };
        var wall = new Model { Parent = tower };
        var row = new Model { Parent = wall };
        var brick = new Part { Parent = row, Position = new(0, -25, 0) };
        var foundation = new Part { Parent = tower, Anchored = true, Position = new(20, -30, 0) };
        using var world = new PhysicsWorld(workspace, 0);
        world.Advance(1d / 60);
        if (brick.Parent != row) throw new Exception("Disabled fall height removed a brick.");
        workspace.FallHeightEnabled = true;
        world.Advance(2d / 60);
        if (brick.Parent != null || brick.IsDestroyed || row.Parent != null || wall.Parent != null ||
            tower.Parent != workspace || foundation.Parent != tower)
            throw new Exception("Fall height must unparent the falling brick and only its emptied model ancestors.");
    }

    private static void CheckDebrisFrameAllocations()
    {
        var workspace = (Workspace)new DataModel().Workspace;
        using var world = new PhysicsWorld(workspace, 0);
        for (var index = 0; index < 402; index++)
            _ = new Part { Position = new(index * 10, 40, 0), Parent = workspace };
        world.Advance(0);
        world.Advance(0);
        var start = GC.GetAllocatedBytesForCurrentThread();
        world.Advance(0);
        var bytes = GC.GetAllocatedBytesForCurrentThread() - start;
        Console.WriteLine($"402-body frame publication allocated {bytes} bytes");
        if (bytes > 32 * 1024) throw new Exception("Debris publication rebuilt its frame snapshot buffer.");
    }

    private static void CheckAnchoredAssemblyAllocations()
    {
        const int count = 3000;
        var parts = Enumerable.Range(0, count)
            .Select(index => (BasePart)new Part { Anchored = index == 0 }).ToHashSet();
        var chain = parts.OrderByDescending(part => part.Anchored).ToArray();
        var joints = new RigidJoint[count - 1];
        for (var index = 0; index < joints.Length; index++)
            joints[index] = (RigidJoint)Instance.Create("Weld");
        for (var index = 0; index < joints.Length; index++)
        {
            joints[index].Part0 = chain[index];
            joints[index].Part1 = chain[index + 1];
        }
        joints[1499].Enabled = false;

        _ = AnchoredAssemblies.FindParts(parts, joints);
        var start = GC.GetAllocatedBytesForCurrentThread();
        var fixedParts = AnchoredAssemblies.FindParts(parts, joints);
        var bytes = GC.GetAllocatedBytesForCurrentThread() - start;
        if (fixedParts.Count != 1500 || fixedParts.Contains(chain[1500]) || bytes > 240_000)
            throw new Exception($"Anchored assembly traversal found {fixedParts.Count} parts and allocated {bytes} bytes.");
        Console.WriteLine($"PASS anchored assembly split retains 1500 fixed parts with {bytes} bytes allocated");
    }

    private static void CheckStaticCandidates()
    {
        var brick = new RigidBody(0) { Size = new(2, 2, 2), Frame = CFrame.Identity, CanCollide = true };
        var floor = new RigidBody(1)
        {
            Size = new(8, 2, 8), Frame = new(new(0, -2, 0)), IsAnchored = true, CanCollide = true,
        };
        var bodies = new List<RigidBody> { brick, floor };
        for (var index = 2; index < 1002; index++)
            bodies.Add(new(index)
            {
                Size = new(2, 2, 2), Frame = new(new(0, 0, index * 4)), IsAnchored = true, CanCollide = true,
            });

        foreach (var body in bodies) body.UpdateBounds();
        var spatialIndex = new StaticColliderIndex();
        spatialIndex.Synchronize(bodies);
        var candidates = new List<RigidBody>();
        spatialIndex.AddCandidates(brick, [], candidates);
        if (candidates.Count != 1 || candidates[0] != floor)
            throw new Exception($"Expected only the nearby floor out of 1001 anchored colliders, got {candidates.Count}.");

        var solver = new PhysicsSolver();
        var contacts = solver.Step(bodies, 0, 1f / 120);
        if (contacts.Count != 4)
            throw new Exception($"Expected four contacts from the nearby floor, got {contacts.Count}.");

        floor.Frame = new(new Vector3(0, -20, 0));
        bodies[^1].Frame = new(new Vector3(0, -2, 0));
        contacts = solver.Step(bodies, 0, 1f / 120);
        if (contacts.Count != 4 || contacts[0].B != bodies[^1])
            throw new Exception("Moving anchored colliders must update the collision candidates before the next solve.");
    }

    private static void CheckGravityReversal()
    {
        var body = new RigidBody(1) { Size = new(2, 2, 2), Frame = Woorf.Engine.Datatypes.CFrame.Identity,
            LinearVelocity = new(0, 500, 0), Material = new(1, 0, 0), CanCollide = true };
        var ceiling = new RigidBody(2) { Size = new(10, 0.1f, 10), Frame = new(new(0, 1.35f, 0)),
            Material = new(1, 0, 0), CanCollide = true, IsAnchored = true };
        new PhysicsSolver().Step([body, ceiling], 120000, 1f / 120);
        if (body.LinearVelocity.Y >= -600)
            throw new Exception("Swept collision candidates missed a ceiling reached before gravity reverses the motion.");
    }
}
