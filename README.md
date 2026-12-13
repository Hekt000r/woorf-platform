# Woorf

Woorf embeds the official Luau compiler and VM in a C# runtime. Run a script,
load a filesystem project, or play locally on Windows or in a browser.

- [Documentation](docs/README.md) links each subsystem to source files, API contracts and tests.
- [HANDOFF.md](HANDOFF.md) maps the codebase and records current capabilities and limits.
- [AGENTS.md](AGENTS.md) covers the development workflow, tests and C# documentation.
- [Architecture and goals](docs/architecture.md) explains the shared engine and host boundaries.
- [Launcher guide](docs/launcher.md) lists commands for interactive use and automation.

## Quick start

From PowerShell, run `./woorf` for an interactive project picker, build commands,
play modes and test suites. Use the arrow keys and Enter to select, Esc to go back
and Q to quit. The launcher uses Node.js 22+ with no npm install. The build
prerequisites below still apply.

```powershell
./woorf play                     # Brickbattle if available, otherwise Obby
./woorf play obby --clients 2
./woorf import MyPlace.rbxlx ./ImportedPlace
./woorf build
./woorf test brickbattle
./woorf web                      # Build and serve locally
./woorf serve                    # Reuse the existing browser build
./woorf refresh                  # Update game files after Luau edits
```

For automation, use `node woorf.mjs list --json` and
`node woorf.mjs test --case "Explosion" --json`. See the
[launcher guide](docs/launcher.md) for flags, exit codes and examples.

Play [Last Platform Standing](examples/last-platform/README.md), a sky-island knockout
arena with solo bots, shoves, charged jumps, collapsing tiles and automatic rounds:
`dotnet run --project src/Woorf.Cli --no-restore -- examples/last-platform --play`.
Add `--clients 2` for desktop multiplayer. Browser solo instructions and
[keyboard API boundaries](docs/input.md) are documented too.

## Build and run

Prerequisites: .NET 9 SDK, CMake 3.20+, and a C++17 compiler. Ninja is needed for the commands below. On Windows, use an MSVC developer shell or put MinGW-w64 on PATH. Build the native bridge before building C# so its library is copied to the output.

```sh
cmake -S native -B build/native -G Ninja -DCMAKE_BUILD_TYPE=Release
cmake --build build/native --target woorf_luau
dotnet restore tests/Woorf.Cli.Tests --configfile NuGet.Config
dotnet run --project src/Woorf.Cli --no-restore -- examples/hello.luau
```

For IDE work, open [Woorf.slnx](Woorf.slnx) with .NET SDK 9.0.200 or newer.
It includes desktop libraries, CLI and tests. Build the browser project
separately with the [WASM toolchain](docs/browser.md).

Expected script output:

```text
hello world
```

To load a complete project and run its server scripts:

```sh
dotnet run --project src/Woorf.Cli --no-restore -- examples/basic-project
```

See [Roblox place import](docs/project-format.md#importing-a-roblox-place) for .rbxl and .rbxlx conversion. See [filesystem project format](docs/project-format.md) for directory conventions and [runtime compatibility](docs/runtime-compatibility.md) for the implemented API surface. [examples/signals.luau](examples/signals.luau) demonstrates hierarchy events and property-change listeners.

With MinGW, add `-DCMAKE_C_COMPILER=gcc -DCMAKE_CXX_COMPILER=g++` to the configure command. Native libraries are written to `artifacts/native` and copied beside the managed binaries. Rebuild C# after rebuilding the native bridge. Use a separate build directory for each target architecture or compiler.

In a restricted Windows environment where the user NuGet configuration cannot be read, set `$env:APPDATA = Join-Path $PWD '.local'` in PowerShell before invoking .NET. No NuGet packages are required.

## First graphical output

```powershell
dotnet run --project src/Woorf.Cli --no-restore -- examples/graphics-showcase --render
```

The custom OpenGL 3.3 renderer draws live boxes and spheres with depth testing and
lighting, with no external graphics packages. The first window backend requires
Windows and an OpenGL 3.3 driver. WASD/QE moves, arrows orbit, Shift speeds up, and
Escape closes. See [graphics foundations](docs/graphics.md) and the
[showcase](examples/graphics-showcase/README.md) for captures, tests and boundaries.

The playable character scene adds camera-relative walking, jumping and respawn:

```powershell
dotnet run --project src/Woorf.Cli --no-restore -- examples/character-playground --play
```

WASD walks, Space jumps, arrows orbit, R resets, and Escape closes. See
[characters](docs/characters.md) for the single-collider controller and API limits.

Try the [Spinner Obby](examples/obby/README.md) for jump pads, kill strips,
counter-rotating spinners, a checkpoint and a balance-beam finish:

```powershell
dotnet run --project src/Woorf.Cli --no-restore -- examples/obby --play
```

Launch one shared server with two player windows side by side:

```powershell
dotnet run --project src/Woorf.Cli --no-restore -- examples/obby --play --clients 2
```

Focus either window to control that player. See [graphical multiplayer](docs/multiplayer-play.md)
for separate TCP clients and captures. The obby uses engine [touch events](docs/physics.md#touch-events)
for hazards and checkpoints, and a six-face [Sky under Lighting](docs/skybox.md).

The obby includes a scripted [GUI HUD](docs/gui.md) with stage, time, deaths and a
restart button. ScreenGui, frames, text, images, buttons, text boxes, scrolling,
common layouts and modifiers are supported as documented subsets.

## Browser build

The browser host runs the C# engine and official Luau compiled to WebAssembly,
with WebGL2 geometry and a Canvas GUI overlay. Install the .NET 9 `wasm-tools`
workload, then build a project:

```powershell
dotnet workload install wasm-tools
./scripts/build-browser.ps1 -Project examples/obby -Output .local/browser-obby
python -m http.server 8000 --directory .local/browser-obby/wwwroot --bind 127.0.0.1
```

Open `http://127.0.0.1:8000`. See [browser support](docs/browser.md) for prerequisites,
verification and boundaries. This first browser host provides local single-player
play; it does not connect to the native raw-TCP multiplayer server.

## Tests

Module example: `dotnet run --project src/Woorf.Cli -- examples/modules` loads a shared configuration with `require()`. See [module semantics](docs/runtime-compatibility.md#modules). [examples/scheduler.luau](examples/scheduler.luau) demonstrates tasks and child waits; see [scheduler behavior](docs/scheduler.md).

```sh
dotnet run --project tests/Woorf.Cli.Tests --no-restore
```

This dependency-free integration test runner starts the actual CLI and checks script execution, hierarchy APIs, project loading, isolated script environments, and invalid inputs. A failing test returns a nonzero exit code. This is the project's test command; `dotnet test` does not execute this runner.

CLI exit codes: `0` success, `1` file/compilation/execution/native-loading failure, `2` incorrect arguments. Diagnostics go to stderr; script prints go to stdout.

## Scope

The native bridge uses portable CMake and the managed engine uses C#/.NET. Windows x64 and local single-player browser/WASM have bounded runtime and graphics verification. Linux, macOS and mobile hosts remain unverified. The current runtime includes a structural subset of Roblox APIs with signals, property-change events, yielding ModuleScript `require`, and cooperative task scheduling. Local headless client/server execution, RemoteEvents and yielding RemoteFunctions are supported through --clients N; see [client/server runtime](docs/client-server.md). TCP transport supports separate server/client processes. The [OpenGL viewer](docs/graphics.md) provides the first Windows graphical output; an editor remains future work. A custom managed box-and-sphere physics subset runs headlessly and in the viewer; see [physics](docs/physics.md). VM execution budgets and inbound limits are implemented; memory quotas remain absent. See [runtime hardening](docs/runtime-hardening.md).

See [architecture and goals](docs/architecture.md) for the broader goals and [vendor/LUAU.md](vendor/LUAU.md) for upstream provenance and licenses.


The headless spatial subset adds Vector3, core CFrame transforms, and Part CFrame, Position, Size, and Anchored properties. See [spatial types](docs/spatial-types.md) and run `examples/parts.luau` for a complete example.

See [CFrame and Part transforms](docs/cframe.md) and run `examples/cframe.luau` to rotate and move a Part.

[Part and Model pivots](docs/pivots.md) support moving groups while preserving relative transforms. Run `examples/pivots.luau` for an example.

[Model bounds](docs/bounds.md) expose `GetBoundingBox()` and `GetExtentsSize()`. Try `examples/bounds.luau`.

Run a server and separate clients using [TCP transport](docs/socket-transport.md).

See the [backend API readiness audit](docs/backend-api-readiness.md) for the pinned
reference snapshot, measured subset, confirmed gaps, and prioritized API roadmap.

The [backend API milestone](docs/backend-apis.md) documents the implemented audit
paths, local persistence contract, and remaining compatibility limits.

The [headless round game](examples/round-game/README.md) combines persistent test
profiles, inventory, teams, rounds and validated client requests. Its acceptance
test runs separate TCP processes and verifies progress after a server restart.

Run the [physics boxes scene](examples/physics-boxes/README.md) to observe a falling
box through two headless clients. The solver is custom, dependency-free managed C#.
