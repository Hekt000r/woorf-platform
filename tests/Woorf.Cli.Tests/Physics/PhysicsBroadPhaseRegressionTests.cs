using Woorf.Engine.DataModel;
using Woorf.Engine.Datatypes;
using Woorf.Engine.Physics;
using Woorf.Engine.Scripting;

static class PhysicsBroadPhaseRegressionTests
{
    internal static int Run() => RunCheck("solver", false) + RunCheck("touch tracker", true)
        + CheckNonphysicalHierarchy() + CheckRaycastAllocations() + CheckSolverAllocations()
        + CheckDebrisContactAllocations() + CheckDebrisTouchAllocations() + CheckLocalSubsteps()
        + CheckFlatLanding() + CheckReboundTouch() + CheckChangingCandidates();

    private static int CheckChangingCandidates()
    {
        var bodies = CreateDebrisBodies();
        var solver = new PhysicsSolver();
        var order = new PhysicsBodyOrder(static body => body.CanCollide);
        var swept = new PhysicsBodyOrder(static body => body.CanCollide, swept: true);
        int Step(float height)
        {
            for (var i = 1; i < bodies.Length; i++)
                bodies[i].Frame = bodies[i].Frame.WithPosition(new(i * 3 - 145, height, 0));
            return solver.Step(bodies, 0, 1f / 120, order, sweptOrder: swept).Count;
        }
        Step(2);
        Step(10);
        var start = GC.GetAllocatedBytesForCurrentThread();
        var landed = Step(2);
        var airborne = Step(10);
        var bytes = GC.GetAllocatedBytesForCurrentThread() - start;
        if (landed == 384 && airborne == 0 && bytes < 4096)
        {
            Console.WriteLine($"PASS changing debris candidates retain contact counts with {bytes} bytes allocated");
            return 0;
        }
        Console.Error.WriteLine($"FAIL changing debris candidates: {landed} landed, {airborne} airborne, {bytes} bytes");
        return 1;
    }

    private static int CheckFlatLanding()
    {
        var workspace = (Workspace)new DataModel().Workspace;
        using var world = new PhysicsWorld(workspace, 0);
        _ = new Part { Anchored = true, Size = new(40, 1, 40), Position = new(0, -0.5f, 0), Parent = workspace };
        var brick = new Part { Size = new(4, 1, 2), Position = new(3, 0.5f, 0), Parent = workspace };
        var neighbor = new Part { Size = brick.Size, Position = new(7, 0.5f, 0), Parent = workspace };
        world.Advance(0.1);
        var settled = world.GetContacts(brick).Count == 8 && brick.AssemblyAngularVelocity == default &&
            brick.AssemblyLinearVelocity == default;
        neighbor.AssemblyLinearVelocity = new(-20, 0, 0);
        world.Advance(0.1 + 1d / 120);
        if (settled && brick.AssemblyLinearVelocity.X < -1)
        {
            Console.WriteLine("PASS touching flat bricks settle without drift and respond to a side impact");
            return 0;
        }
        Console.Error.WriteLine($"FAIL flat support: settled {settled}, impact velocity {brick.AssemblyLinearVelocity}");
        return 1;
    }
    private static int CheckReboundTouch()
    {
        var workspace = (Workspace)new DataModel().Workspace;
        workspace.Gravity = 0;
        using var world = new PhysicsWorld(workspace, 0);
        _ = new Part { Anchored = true, Size = new(1, 10, 10), Position = new(2, 0, 0),
            CustomPhysicalProperties = new(1, 0, 1), Parent = workspace };
        var ball = new Part { Shape = PartType.Ball, Size = new(1, 1, 1), AssemblyLinearVelocity = new(1200, 0, 0),
            CustomPhysicalProperties = new(1, 0, 1), Parent = workspace };
        var sensor = new Part { CanCollide = false, Size = new(0.2f, 2, 2), Position = new(-3, 0, 0), Parent = workspace };
        var events = "";
        sensor.Touched.Connect(_ => events += "begin");
        sensor.TouchEnded.Connect(_ => events += "end");
        world.Advance(1d / 120);
        if (events == "beginend" && ball.Position.X < -4)
        {
            Console.WriteLine("PASS a rebound reaches a moving-world sensor outside the initial sweep");
            return 0;
        }
        Console.Error.WriteLine($"FAIL rebound: events {events}, ball X {ball.Position.X}");
        return 1;
    }

    private static int CheckLocalSubsteps()
    {
        var workspace = (Workspace)new DataModel().Workspace;
        workspace.Gravity = 60;
        using var world = new PhysicsWorld(workspace, 0);
        var falling = new Part { Position = new(0, 10, 0), Parent = workspace };
        var floor = new Part { Anchored = true, Size = new(500, 1, 20), Position = new(0, -0.5f, 0), Parent = workspace };
        var resting = new Part { Size = new(2, 2, 2), Position = new(10, 1, 0), Parent = workspace };
        world.Advance(1d / 120);
        var transitions = 0;
        resting.Touched.Connect(_ => transitions++);
        resting.TouchEnded.Connect(_ => transitions++);
        var fast = new Part { Size = new(1, 1, 1), Position = new(100, 4, 0),
            AssemblyLinearVelocity = new(0, -1200, 0), Parent = workspace };
        world.Advance(2d / 120);
        if (MathF.Abs(falling.Position.Y - 9.9875f) < 0.00001f && fast.Position.Y > 0 &&
            transitions == 0 && resting.GetTouchingParts().Contains(floor))
        {
            Console.WriteLine("PASS a fast impact preserves distant integration and sustained floor touches");
            return 0;
        }
        Console.Error.WriteLine($"FAIL isolated impact: falling Y {falling.Position.Y}, fast Y {fast.Position.Y}, transitions {transitions}");
        return 1;
    }

    private static int RunCheck(string component, bool trackTouches)
    {
        var name = $"{component} culls earlier anchored bodies separated on X";
        try
        {
            CheckCulling(trackTouches);
            Console.WriteLine($"PASS {name}");
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine($"FAIL {name}: {error.Message}");
            return 1;
        }
    }

    private static void CheckCulling(bool trackTouches)
    {
        var workspace = (Workspace)new DataModel().Workspace;
        using var tracker = new PhysicsTouchTracker(workspace);
        var separatedOnX = CreateBodies(workspace, false);
        var separatedOnY = CreateBodies(workspace, true);
        var xBytes = Measure(separatedOnX);
        var yBytes = Measure(separatedOnY);
        if (xBytes > yBytes + 1024)
            throw new Exception($"X-separated pairs allocated {xBytes} bytes versus {yBytes} on Y. They reached narrow phase.");

        long Measure(Dictionary<BasePart, RigidBody> entries)
        {
            var bodies = entries.Values.ToArray();
            var solver = new PhysicsSolver();
            var moved = new HashSet<RigidBody>();
            if (trackTouches) tracker.Synchronize(entries, []);
            void Run()
            {
                if (trackTouches) tracker.Capture(bodies, moved);
                else solver.Step(bodies, 0, 1f / 60);
            }
            Run();
            var start = GC.GetAllocatedBytesForCurrentThread();
            for (var iteration = 0; iteration < 4; iteration++) Run();
            return GC.GetAllocatedBytesForCurrentThread() - start;
        }
    }

    private static int CheckNonphysicalHierarchy()
    {
        var workspace = (Workspace)new DataModel().Workspace;
        using var world = new PhysicsWorld(workspace, 0);
        var part = new Part { Anchored = true, Parent = workspace };
        world.Advance(0);
        var sound = Instance.Create("Sound");
        sound.Parent = part;
        sound.Destroy();
        if (!world.NeedsSimulationTick)
        {
            Console.WriteLine("PASS sound hierarchy changes leave idle physics idle");
            return 0;
        }
        Console.Error.WriteLine("FAIL sound hierarchy changes scheduled an idle physics tick");
        return 1;
    }

    private static int CheckRaycastAllocations()
    {
        var workspace = new DataModel().Workspace;
        _ = new Part { Anchored = true, Size = new(2, 2, 2), Position = new(0, 0, -5), Parent = workspace };
        for (var index = 1; index <= 1024; index++)
            _ = new Part { Anchored = true, Position = new(index * 4, 0, -5), Parent = workspace };
        var direction = new Vector3(0, 0, -10);
        _ = HeadlessRaycast.FindHitPosition(workspace, default, direction, null);
        var before = GC.GetAllocatedBytesForCurrentThread();
        var hit = HeadlessRaycast.FindHitPosition(workspace, default, direction, null);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        if (hit == new Vector3(0, 0, -4) && allocated < 48 * 1024)
        {
            Console.WriteLine("PASS short raycasts avoid per-part heap allocations");
            return 0;
        }
        Console.Error.WriteLine($"FAIL short raycast returned {hit} and allocated {allocated} bytes");
        return 1;
    }

    private static int CheckSolverAllocations()
    {
        var workspace = (Workspace)new DataModel().Workspace;
        var bodies = CreateBodies(workspace, false, 1024).Values.ToArray();
        var order = new PhysicsBodyOrder(static body => body.CanCollide);
        var swept = new PhysicsBodyOrder(static body => body.CanTouch || body.CanCollide, swept: true);
        var solver = new PhysicsSolver();
        IReadOnlyList<BodyContact> Step() => solver.Step(bodies, 0, 1f / 120, bodyOrder: order, sweptOrder: swept);
        _ = Step();
        var before = GC.GetAllocatedBytesForCurrentThread();
        var contacts = Step();
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        if (contacts.Count == 0 && allocated < 2048)
        {
            Console.WriteLine("PASS physics reuses its sweep buffers in a steady scene");
            return 0;
        }
        Console.Error.WriteLine($"FAIL physics sweep found {contacts.Count} contacts and allocated {allocated} bytes");
        return 1;
    }

    private static int CheckDebrisContactAllocations()
    {
        var bodies = CreateDebrisBodies();
        var order = new PhysicsBodyOrder(static body => body.CanCollide);
        var swept = new PhysicsBodyOrder(static body => body.CanTouch || body.CanCollide, swept: true);
        var solver = new PhysicsSolver();
        int Step() => solver.Step(bodies, 0, 1f / 120, bodyOrder: order, sweptOrder: swept).Count;
        _ = Step();
        var before = GC.GetAllocatedBytesForCurrentThread();
        var contacts = Step();
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        if (contacts == 384 && allocated < 4096)
        {
            Console.WriteLine($"PASS debris contact step retains {contacts} contact points with {allocated} bytes allocated");
            return 0;
        }
        Console.Error.WriteLine($"FAIL debris contact step retained {contacts} contact points and allocated {allocated} bytes");
        return 1;
    }

    private static int CheckDebrisTouchAllocations()
    {
        var workspace = (Workspace)new DataModel().Workspace;
        using var tracker = new PhysicsTouchTracker(workspace);
        var bodies = CreateDebrisBodies();
        var parts = bodies.ToDictionary(body => (BasePart)new Part
        {
            CFrame = body.Frame, Size = body.Size, Anchored = body.IsAnchored, Parent = workspace,
        }, body => body);
        tracker.Synchronize(parts, []);
        var moved = new HashSet<RigidBody>(bodies.Skip(1));
        tracker.Capture(bodies, moved);
        tracker.Capture(bodies, moved);
        var before = GC.GetAllocatedBytesForCurrentThread();
        tracker.Capture(bodies, moved);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        tracker.Publish();
        var touching = parts.Keys.Single(part => part.Anchored).GetTouchingParts().Count;
        if (touching == 96 && allocated < 2048)
        {
            Console.WriteLine($"PASS debris touch scan retains {touching} pairs with {allocated} bytes allocated");
            return 0;
        }
        Console.Error.WriteLine($"FAIL debris touch scan retained {touching} pairs and allocated {allocated} bytes");
        return 1;
    }

    private static RigidBody[] CreateDebrisBodies()
    {
        var bodies = new RigidBody[97];
        bodies[0] = new(0) { IsAnchored = true, CanCollide = true, Size = new(300, 2, 10), Frame = CFrame.Identity };
        for (var index = 1; index < bodies.Length; index++)
            bodies[index] = new(index)
            {
                CanCollide = true, Size = new(2, 2, 2),
                Frame = new CFrame(new Vector3(index * 3 - 145, 2, 0)),
                Material = PhysicalProperties.Default,
            };
        foreach (var body in bodies) body.UpdateBounds();
        return bodies;
    }

    private static Dictionary<BasePart, RigidBody> CreateBodies(Workspace workspace, bool separateOnY, int staticCount = 64)
    {
        var bodies = new Dictionary<BasePart, RigidBody>();
        for (var index = 0; index <= staticCount; index++)
        {
            var body = new RigidBody(index)
            {
                IsAnchored = index < staticCount,
                CanCollide = true,
                Shape = PartType.Ball,
                Size = new Vector3(2, 2, 2),
                Frame = new CFrame(new Vector3(index * 5, separateOnY && index == staticCount ? 5 : 0, 0))
            };
            body.UpdateBounds();
            bodies.Add(new Part { Parent = workspace }, body);
        }
        return bodies;
    }
}
