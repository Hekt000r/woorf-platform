# Woorf handoff

Updated 2026-12-13. Read [AGENTS.md](AGENTS.md) for development rules and
[README.md](README.md) for setup. Run `git status --short` for the live state.
Use the [documentation index](docs/README.md) for file-by-file guides and tests.
This checkout includes ongoing local changes and untracked source, including
the launcher and an imported game. A fresh checkout may lack those files.

## What runs

Woorf is a .NET 9 runtime embedding the official Luau compiler and VM.
It runs individual scripts, filesystem projects, isolated local clients and
separate TCP processes. Windows has a native OpenGL viewer. Browser play uses
WebAssembly and a local server/client pair. The browser has no raw TCP multiplayer.

The engine implements a subset of Roblox behavior, including scheduled scripts,
signals, instances, remote calls, local persistence, character control, a managed
box/sphere solver, GUI, tools and place import. Check
[runtime compatibility](docs/runtime-compatibility.md),
[backend APIs](docs/backend-apis.md) and [runtime limits](docs/runtime-hardening.md)
before relying on an API. Import warnings are written to `import-report.json`.
The [audit](docs/backend-api-readiness.md) is a historical snapshot. Its recorded
source paths and hashes predate the folder reorganization.

## Start here

Run commands at the repository root with Node.js 22+ and the
[build prerequisites](README.md#build-and-run). No npm install is required.

```powershell
node woorf.mjs list --json
node woorf.mjs build
node woorf.mjs run examples/hello.luau --no-build
node woorf.mjs test --no-build
node woorf.mjs play obby
```

For desktop physics performance measurements, use `node woorf.mjs play brickbattle-play --release`
when the import is present. [Collision substeps](docs/physics.md) now follow
fast bodies and nearby contacts. Dense connected piles can still be expensive.

When the local 2011 import is present, run `node woorf.mjs play natural-disasters --release`.
It can load a new map and teleport the player into a round. Map and disaster
selection are random. [Local physics limits](docs/physics.md#dense-scenes-in-local-play)
bound catch-up during collapse. [Legacy surface joints](docs/physics.md#legacy-surface-joints)
now connect released map blocks to one another and the island. Reimport older
projects that lack surface data. Hinges and motors currently hold their initial angles.
Full round coverage is pending. See [legacy player data](docs/runtime-compatibility.md),
[movement](docs/pivots.md) and [query limits](docs/backend-apis.md).

[Woorf.slnx](Woorf.slnx) contains the desktop libraries, CLI and executable tests.
Use SDK 9.0.200 or newer for this solution format. The optional
[browser project](src/Woorf.Browser/Woorf.Browser.csproj) builds separately
with the [WASM workload and native archives](docs/browser.md).
[Shared source settings](src/Directory.Build.props) enable nullable analysis,
implicit usings and XML documentation output. CS1591 now fails the build for missing public XML comments.
The seven [source guides](docs/README.md) cover internal code, native and
browser adapters, project scripts, tests and examples. Run
`node scripts/check-docs.mjs` to find broken local paths and unmapped files.
The CLI entry point is internal, so its generated XML can have an empty members list.

## Follow a request through the code

| Task | Entry point and next stop |
| --- | --- |
| Launcher | [woorf.mjs](woorf.mjs) executes plans from [commands.mjs](scripts/woorf/commands.mjs). Menu and local preview server live alongside the planner. |
| CLI | [Program.cs](src/Woorf.Cli/Program.cs) dispatches import, rendering, socket and headless modes. [LuauRuntime](src/Woorf.Engine/LuauRuntime.cs) owns headless execution. |
| Load or import a game | [ProjectLoader](src/Woorf.Engine/Projects/ProjectLoader.cs) reads `woorf.project.json`, service folders and optional `instances.json`. [Import](src/Woorf.Engine/Projects/Import) handles binary and XML places. See [project format](docs/project-format.md). |
| Execute Luau | [LuauSession](src/Woorf.Engine/Scripting/LuauSession.cs) creates the VM, loads embedded scripts in dependency order and drives stepping and shutdown. [Interop](src/Woorf.Engine/Scripting/Interop) calls the [C++ bridge](native). [Vendor provenance](vendor/LUAU.md) covers the VM. |
| Add an instance member | Start in [DataModel](src/Woorf.Engine/DataModel) with `ClassCatalog.cs`, `Instance.cs` and the feature folder. Follow [property dispatch](src/Woorf.Engine/Scripting/InstanceBindings.Properties.cs), [method dispatch](src/Woorf.Engine/Scripting/InstanceBindings.cs) and [backend bindings](src/Woorf.Engine/Scripting/Backend). Value codecs and spatial queries have separate folders under Scripting. |
| Trace a frame | [LocalPlayHost](src/Woorf.Engine/Networking/LocalPlayHost.cs) exposes the client graph. [LocalNetworkHost.Pump](src/Woorf.Engine/Networking/LocalNetworkHost.Play.cs) processes messages, steps sessions and synchronizes replicas. See [scheduler](docs/scheduler.md). |
| Physics and characters | [PhysicsWorld](src/Woorf.Engine/Physics/PhysicsWorld.cs) steps at 120 Hz and publishes motion. [Synchronization](src/Woorf.Engine/Physics/PhysicsWorld.Synchronization.cs) tracks membership, assemblies and collider changes. [Characters](src/Woorf.Engine/Characters) contains controllers and lifecycle. |
| Networking and saves | [Replication](src/Woorf.Engine/Networking/Replication) maps graphs and wire values. [Transport](src/Woorf.Engine/Networking/Transport) handles sockets and identity. [Persistence](src/Woorf.Engine/Persistence) owns local storage. See [client/server](docs/client-server.md) and [TCP](docs/socket-transport.md). |
| Presentation | [WorldView](src/Woorf.Presentation/WorldView.cs) composes frames. [SceneDrawState](src/Woorf.Graphics/SceneDrawState.cs) prepares shared batches. [Gui](src/Woorf.Engine/Gui) owns layout, interactions and the core overlay. |
| Platform integration | [Desktop rendering](src/Woorf.Cli/Rendering) owns viewer input and play. Browser [startup and frames](src/Woorf.Browser/Program.cs) and [input exports](src/Woorf.Browser/BrowserApp.Input.cs) connect to [JavaScript](src/Woorf.Browser/wwwroot). |
| Tests | [Program.cs](tests/Woorf.Cli.Tests/Program.cs) routes flags. [DefaultSuite](tests/Woorf.Cli.Tests/Runner/DefaultSuite.cs) runs integration groups. [ScriptCases](tests/Woorf.Cli.Tests/Runner/ScriptCases.cs) runs Luau through real CLI processes. Tests are grouped by subsystem. |

## Examples and local state

- [Obby](examples/obby) exercises character movement and the HUD.
  [Last Platform Standing](examples/last-platform/README.md) implements game rules in Luau.
  [Round game](examples/round-game/README.md) exercises TCP and persistence across restarts.
- The launcher prefers `brickbattle-play/` when present and falls back to Obby.
  The root place file and the imported project are separate inputs. Use the
  [launcher import option](docs/launcher.md#interactive-use) with a new directory.
  See [physics observations](docs/brickbattle-physics/README.md).
- Desktop native libraries come from `artifacts/native/`. Browser publication
  writes `artifacts/browser-<game>/wwwroot`. Local data lives under `.woorf/`.
  Build trees, logs and captures are disposable outputs. Preserve game saves.

## Verification and open work

On Windows, the desktop solution and Debug browser project built without warnings.
The default runner reported 337 passes, the separate OpenGL suite 7, the launcher
10 and the Obby WebAssembly runtime under Node 13. The core GUI suite also passed.
The WASM run exercised managed code and JS exports. Browser canvas/WebGL visuals
and a fresh Release AOT publish were outside this verification pass.

Direct test invocations return 1 when a case filter matches nothing and 2 for
unknown arguments. The default suite excludes several optional suites.
Use [launcher commands](docs/launcher.md) to choose checks for the affected host.

Editor tooling, wider platform support, hosted services and production hardening
remain open. See [architecture and goals](docs/architecture.md) for design decisions.
