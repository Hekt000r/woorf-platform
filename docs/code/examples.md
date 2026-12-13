# Example projects and fixtures

[Guide index](../README.md) · [Filesystem conventions](../project-format.md)

Run a standalone file with the launcher run command and its relative path. For a project use its directory name, such as obby. Inspect its manifest and service folders together. A server script, a client script and a module have different startup paths even when their filenames share a prefix.

## Small reproductions

- [hello.luau](../../examples/hello.luau), [Main.server.luau](../../examples/basic-project/src/ServerScriptService/Main.server.luau) — Compare standalone output with a script that uses the loaded hierarchy and creates runtime objects.
- [parts.luau](../../examples/parts.luau), [cframe.luau](../../examples/cframe.luau), [pivots.luau](../../examples/pivots.luau), [bounds.luau](../../examples/bounds.luau) — Isolate geometry, coordinate frames, hierarchy movement and extents before opening a viewer.
- [signals.luau](../../examples/signals.luau), [scheduler.luau](../../examples/scheduler.luau) — Examine event delivery and deferred work.
- [Config.luau](../../examples/modules/src/ReplicatedStorage/Config.luau), [Main.server.luau](../../examples/modules/src/ServerScriptService/Main.server.luau) — Follow a shared module into a server require.
- [Main.server.luau](../../examples/client-server/src/ServerScriptService/Main.server.luau), [Main.client.luau](../../examples/client-server/src/StarterPlayer/StarterPlayerScripts/Main.client.luau) — Pair the authoritative script with its client entry point. Run with local clients enabled.
- [Main.server.luau](../../examples/remote-functions/src/ServerScriptService/Main.server.luau), [Main.client.luau](../../examples/remote-functions/src/StarterPlayer/StarterPlayerScripts/Main.client.luau) — Trace yielding calls and results across sessions.

## Viewer and networking workloads

- [Main.server.luau](../../examples/character-playground/src/ServerScriptService/Main.server.luau) — Set up a movement scene. See [playground controls](../../examples/character-playground/README.md).
- [Main.server.luau](../../examples/graphics-showcase/src/ServerScriptService/Main.server.luau) — Construct the [graphics fixture](../../examples/graphics-showcase/README.md) used for viewer captures.
- [Main.server.luau](../../examples/physics-boxes/src/ServerScriptService/Main.server.luau), [Observe.client.luau](../../examples/physics-boxes/src/StarterPlayer/StarterPlayerScripts/Observe.client.luau) — Compare simulation with the state received by two clients in the [physics fixture](../../examples/physics-boxes/README.md).
- [Main.server.luau](../../examples/round-game/src/ServerScriptService/Main.server.luau), [Profiles.luau](../../examples/round-game/src/ServerScriptService/Profiles.luau), [Round.luau](../../examples/round-game/src/ServerScriptService/Round.luau) — Coordinate startup, persistent profiles and the lifecycle of one [round](../../examples/round-game/README.md).
- [Play.client.luau](../../examples/round-game/src/StarterPlayer/StarterPlayerScripts/Play.client.luau) — Drive player actions against server-side validation. The restart acceptance test is in the [network guide](network.md).

## Playable projects

- [Main.server.luau](../../examples/obby/src/ServerScriptService/Main.server.luau), [Course.luau](../../examples/obby/src/ServerScriptService/Course.luau), [Sky.server.luau](../../examples/obby/src/ServerScriptService/Sky.server.luau) — Separate checkpoint and gameplay logic from course construction and the background in [Obby](../../examples/obby/README.md).
- [Hud.client.luau](../../examples/obby/src/StarterPlayer/StarterPlayerScripts/Hud.client.luau) — Build the local progress display from game state.
- [Main.server.luau](../../examples/last-platform/src/ServerScriptService/Main.server.luau), [Match.luau](../../examples/last-platform/src/ServerScriptService/Match.luau), [Roster.luau](../../examples/last-platform/src/ServerScriptService/Roster.luau) — Follow startup into the round state machine and participant list in [Last Platform Standing](../../examples/last-platform/README.md).
- [Arena.luau](../../examples/last-platform/src/ServerScriptService/Arena.luau), [Bots.luau](../../examples/last-platform/src/ServerScriptService/Bots.luau), [Combat.luau](../../examples/last-platform/src/ServerScriptService/Combat.luau) — Separate arena layout and collapse, autonomous participants and action handling from engine simulation.
- [Hud.client.luau](../../examples/last-platform/src/StarterPlayer/StarterPlayerScripts/Hud.client.luau), [Ui.luau](../../examples/last-platform/src/StarterPlayer/StarterPlayerScripts/Ui.luau) — Connect client state and inputs to reusable UI construction.
- [ObbyTests.cs](../../tests/Woorf.Cli.Tests/Examples/ObbyTests.cs), [ObbyHudTests.cs](../../tests/Woorf.Cli.Tests/Examples/ObbyHudTests.cs) — Verify the course and client-visible progress independently.
- [ArenaEngineTests.cs](../../tests/Woorf.Cli.Tests/Examples/ArenaEngineTests.cs), [ArenaGameTests.cs](../../tests/Woorf.Cli.Tests/Examples/ArenaGameTests.cs) — Separate reusable engine behavior from round-specific game checks.

## Local import

When available, the root brickbattle.rbxlx is the place input. The separate brickbattle-play directory contains a project manifest, import-report.json and src/instances.json with serialized nodes and embedded script sources. Use the report to distinguish a conversion omission from a runtime failure. The launcher detects this project by its manifest. No imported data is required to build the engine.
