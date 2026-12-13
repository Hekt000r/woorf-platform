# Simulation, characters and equipment

[Guide index](../README.md) · [Physics](../physics.md) · [Characters](../characters.md) · [Input](../input.md)

## Follow one physics tick

For stalls after releasing large builds, see [dense local play](../physics.md#dense-scenes-in-local-play).
The clock regression checks catch-up and simultaneous floor impacts through LocalPlayHost.

For legacy spatial queries, [RegionQuery.cs](../../src/Woorf.Engine/Scripting/Queries/RegionQuery.cs)
filters world bounds and limits results. [BackendServiceCases.cs](../../tests/Woorf.Cli.Tests/Scripting/BackendServiceCases.cs)
checks region exclusions and ray return values through Luau.

- [PhysicsWorld.cs](../../src/Woorf.Engine/Physics/PhysicsWorld.cs), [PhysicsWorld.Synchronization.cs](../../src/Woorf.Engine/Physics/PhysicsWorld.Synchronization.cs) — Translate hierarchy mutations into bodies, then accumulate elapsed time for 120 Hz simulation. At most 30 fixed steps run per advance. Publish motion only if the original part snapshot still matches, so script edits survive callbacks.
- [RigidBody.cs](../../src/Woorf.Engine/Physics/RigidBody.cs), [CompoundBody.cs](../../src/Woorf.Engine/Physics/CompoundBody.cs), [AnchoredAssemblies.cs](../../src/Woorf.Engine/Physics/AnchoredAssemblies.cs) — Represent individual colliders, connected motion and fixation through joints. Recheck membership and inherited velocities when a joint is removed.
- [PhysicsBodyOrder.cs](../../src/Woorf.Engine/Physics/PhysicsBodyOrder.cs), [PhysicsBroadPhase.cs](../../src/Woorf.Engine/Physics/PhysicsBroadPhase.cs), [StaticColliderIndex.cs](../../src/Woorf.Engine/Physics/StaticColliderIndex.cs) — Reuse sweep buffers as candidates change. Separate trees index cached static geometry and the swept paths of bodies waiting for the final pass. Check dirty flags when moving an anchored part.
- [CollisionSubsteps.cs](../../src/Woorf.Engine/Physics/CollisionSubsteps.cs), [PhysicsSolver.cs](../../src/Woorf.Engine/Physics/PhysicsSolver.cs) — Refine fixed steps for fast motion, prepare compounds and resolve candidate pairs. The solver reuses its result buffers. Consume contacts before the next solve.
- [BoxCollision.cs](../../src/Woorf.Engine/Physics/BoxCollision.cs), [ShapeCollision.cs](../../src/Woorf.Engine/Physics/ShapeCollision.cs) — Distinguish box-specific geometry from dispatch for supported shape pairs.
- [ContactConstraint.cs](../../src/Woorf.Engine/Physics/ContactConstraint.cs), [PhysicsContact.cs](../../src/Woorf.Engine/Physics/PhysicsContact.cs) — Resolve motion constraints and expose contact points, normals and separation to consumers.
- [PhysicsTouchTracker.cs](../../src/Woorf.Engine/Physics/PhysicsTouchTracker.cs) — Accumulates transitions for later delivery. Collision response, touch notification and query visibility have separate flags.
- [BodyVelocity.cs](../../src/Woorf.Engine/DataModel/World/BodyVelocity.cs) — Converts the difference between target and current velocity into a bounded per-axis force.
- [PhysicsBindings.cs](../../src/Woorf.Engine/Scripting/PhysicsBindings.cs) — Expose physical properties, queries and results to scripts.
- [BackendBindings.Touch.cs](../../src/Woorf.Engine/Scripting/Backend/BackendBindings.Touch.cs) — Connect touch-related script operations and events to part state.
- [ShapeQueries.cs](../../src/Woorf.Engine/Physics/ShapeQueries.cs) — Run geometric intersection tests independently of the simulation tick.
- [HeadlessRaycast.cs](../../src/Woorf.Engine/Scripting/Queries/HeadlessRaycast.cs), [HeadlessSpherecast.cs](../../src/Woorf.Engine/Scripting/Queries/HeadlessSpherecast.cs), [QueryFilter.cs](../../src/Woorf.Engine/Scripting/Queries/QueryFilter.cs) — Read query inputs, select eligible parts and resolve casts without the viewer.
- [PhysicsClockTests.cs](../../tests/Woorf.Cli.Tests/Physics/PhysicsClockTests.cs), [PhysicsFoundationTests.cs](../../tests/Woorf.Cli.Tests/Physics/PhysicsFoundationTests.cs), [PhysicsIsolationTests.cs](../../tests/Woorf.Cli.Tests/Physics/PhysicsIsolationTests.cs) — Cover time accumulation, solver behavior and independence of simulation state.
- [PhysicsCases.cs](../../tests/Woorf.Cli.Tests/Physics/PhysicsCases.cs), [PhysicsShapeCases.cs](../../tests/Woorf.Cli.Tests/Physics/PhysicsShapeCases.cs), [PhysicsTouchCases.cs](../../tests/Woorf.Cli.Tests/Physics/PhysicsTouchCases.cs) — Exercise physical behavior through Luau, including runtime shape changes and contact transitions.
- [PhysicsBroadPhaseRegressionTests.cs](../../tests/Woorf.Cli.Tests/Physics/PhysicsBroadPhaseRegressionTests.cs) — Check candidate allocation, distant impacts, sustained touches, rebounds into sensors and flat support. [LegacyPhysicsEffectCases.cs](../../tests/Woorf.Cli.Tests/Physics/LegacyPhysicsEffectCases.cs) covers explosion and mover behavior.
- [PhysicsNetworkTests.cs](../../tests/Woorf.Cli.Tests/Physics/PhysicsNetworkTests.cs), [PhysicsTouchReplicationTests.cs](../../tests/Woorf.Cli.Tests/Physics/PhysicsTouchReplicationTests.cs) — Compare replicated geometry changes and touch behavior across endpoints.

## Follow one character

A player and the player's current character have different lifetimes. Follow replacement through the Players service, authoritative controller and replica before debugging a visual pose. See [presentation](presentation.md) for the display path.

- [Player.cs](../../src/Woorf.Engine/DataModel/Characters/Player.cs), [Player.Character.cs](../../src/Woorf.Engine/DataModel/Characters/Player.Character.cs), [Player.Mouse.cs](../../src/Woorf.Engine/DataModel/Characters/Player.Mouse.cs) — Store identity and team state, announce avatar replacement and expose a persistent mouse. CharacterRemoving precedes reassignment and CharacterAdded follows it.
- [Players.cs](../../src/Woorf.Engine/DataModel/Characters/Players.cs), [Team.cs](../../src/Woorf.Engine/DataModel/Characters/Team.cs), [SpawnLocation.cs](../../src/Woorf.Engine/DataModel/Characters/SpawnLocation.cs) — Control assignment, spawn eligibility and respawn delays. Automatic loading is configurable and interactive preview enables it.
- [Humanoid.cs](../../src/Woorf.Engine/DataModel/Characters/Humanoid.cs), [Humanoid.Movement.cs](../../src/Woorf.Engine/DataModel/Characters/Humanoid.Movement.cs), [Humanoid.Tools.cs](../../src/Woorf.Engine/DataModel/Characters/Humanoid.Tools.cs) — Handle health and protection, horizontal movement and jump requests, and equipment transitions. Health reaching zero can trigger lifecycle changes during callbacks.
- [Tool.cs](../../src/Woorf.Engine/DataModel/Characters/Tool.cs), [PlayerInventory.cs](../../src/Woorf.Engine/DataModel/Characters/PlayerInventory.cs) — Track handles, activation and inventory changes. Check ownership, health and parent before diagnosing missing activation.
- [CharacterWorld.cs](../../src/Woorf.Engine/Characters/CharacterWorld.cs), [NpcWorld.cs](../../src/Woorf.Engine/Characters/NpcWorld.cs) — Synchronize player-owned characters and independent humanoid models with the physics world.
- [CharacterController.cs](../../src/Woorf.Engine/Characters/CharacterController.cs) — Translate movement requests into grounded motion and jumping. Distinguish a requested jump from one the controller accepts.
- [BackendBindings.Characters.cs](../../src/Woorf.Engine/Scripting/Backend/BackendBindings.Characters.cs), [BackendBindings.Tools.cs](../../src/Woorf.Engine/Scripting/Backend/BackendBindings.Tools.cs) — Expose character and equipment state to scripts and route lifecycle requests.
- [CharacterControllerTests.cs](../../tests/Woorf.Cli.Tests/Characters/CharacterControllerTests.cs), [CharacterLifecycleTests.cs](../../tests/Woorf.Cli.Tests/Characters/CharacterLifecycleTests.cs) — Check ground contact, jump, respawn and cleanup.
- [CharacterBindingCases.cs](../../tests/Woorf.Cli.Tests/Characters/CharacterBindingCases.cs), [CharacterCompatibilityTests.cs](../../tests/Woorf.Cli.Tests/Characters/CharacterCompatibilityTests.cs) — Exercise the scripting boundary and legacy character expectations.
- [ToolTests.cs](../../tests/Woorf.Cli.Tests/DataModel/ToolTests.cs) — Cover equipment lifecycle and input behavior independently of a full game.
- [BrickbattleBridgeTests.cs](../../tests/Woorf.Cli.Tests/Examples/BrickbattleBridgeTests.cs), [BrickbattleToolTests.cs](../../tests/Woorf.Cli.Tests/Examples/BrickbattleToolTests.cs) — Run optional checks against an explicitly supplied imported project. Keep gameplay-specific fixtures separate from reusable engine behaviors.
