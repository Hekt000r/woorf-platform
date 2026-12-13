# Build, launcher and test entry points

[Guide index](../README.md) · [Launcher](../launcher.md) · [Build prerequisites](../../README.md#build-and-run) · [Browser setup](../browser.md)

## Build graph

- [Woorf.slnx](../../Woorf.slnx), [NuGet.Config](../../NuGet.Config) — Restore and build the desktop graph. The browser project requires additional WebAssembly tooling and builds independently.
- [Directory.Build.props](../../src/Directory.Build.props) — Shared source target, nullable context, compiler XML generation and missing-comment diagnostics.
- [Woorf.Engine.csproj](../../src/Woorf.Engine/Woorf.Engine.csproj) — Embeds the top-level Scripting Luau files and copies native libraries to outputs. Embedding alone does not execute a new script. Update the bootstrap order explicitly.
- [Woorf.Graphics.csproj](../../src/Woorf.Graphics/Woorf.Graphics.csproj) — Embeds sky textures from Assets/Sky as named resources. Preserve the logical names when reorganizing assets.
- [Woorf.Presentation.csproj](../../src/Woorf.Presentation/Woorf.Presentation.csproj) — Connects the engine and graphics libraries to shared view composition.
- [Woorf.Cli.csproj](../../src/Woorf.Cli/Woorf.Cli.csproj) — Desktop executable referencing all three libraries.
- [Woorf.Browser.csproj](../../src/Woorf.Browser/Woorf.Browser.csproj) — Links native archives, configures the JS entry point and defines trimming and AOT settings.
- [Woorf.Cli.Tests.csproj](../../tests/Woorf.Cli.Tests/Woorf.Cli.Tests.csproj), [PresentationImports.cs](../../tests/Woorf.Cli.Tests/PresentationImports.cs) — Build the executable harness against the real CLI and expose shared presentation types to tests.

- [check-docs.mjs](../../scripts/check-docs.mjs) checks local Markdown targets, guide discoverability and first-party source links in the working tree. It runs without a native build.

## Command routing

- [woorf.ps1](../../woorf.ps1), [woorf.mjs](../../woorf.mjs) — Forward PowerShell arguments and normalize the working directory. The Node entry point executes the plan and propagates failure status in terminal and JSON modes.
- [commands.mjs](../../scripts/woorf/commands.mjs) — Discover projects, validate flags and construct ordered steps. A dry run shows the actual argv without launching the child processes.
- [menu.mjs](../../scripts/woorf/menu.mjs), [server.mjs](../../scripts/woorf/server.mjs) — Interactive selection and loopback preview serving are separate from planning. Check MIME handling when WASM loads from disk but fails over HTTP.
- [launcher.test.mjs](../../scripts/woorf/launcher.test.mjs) — Exercise the real launcher from another directory, including [place import](runtime.md), existing destination protection, errors, filtering and preview serving.
- [Program.cs](../../tests/Woorf.Cli.Tests/Program.cs) — Select a named suite or dispatch the default run. A bad argument exits with status 2.
- [DefaultSuite.cs](../../tests/Woorf.Cli.Tests/Runner/DefaultSuite.cs), [ScriptCases.cs](../../tests/Woorf.Cli.Tests/Runner/ScriptCases.cs) — Register grouped integration tests and script-case producers separately. Filtering is a case-insensitive substring match on script case names. A missing match exits with status 1.
- [ExampleProject.cs](../../tests/Woorf.Cli.Tests/Runner/ExampleProject.cs) — Locate an example by its project manifest above the binary directory, then copy a text fixture without private game data.

## Browser builds and checks

- [build-browser.ps1](../../scripts/build-browser.ps1), [export-browser-game.ps1](../../scripts/export-browser-game.ps1) — Build the native archives and publish managed code, then package game files. Re-export alone is sufficient for supported game-only edits.
- [test-browser-runtime.mjs](../../scripts/test-browser-runtime.mjs), [test-arena-runtime.mjs](../../scripts/test-arena-runtime.mjs), [test-brickbattle-browser.mjs](../../scripts/test-brickbattle-browser.mjs) — Exercise game-specific published WASM packages under Node. Supply the matching wwwroot directory.
- [test-browser-graphics.mjs](../../scripts/test-browser-graphics.mjs), [browser-graphics.html](../../scripts/browser-graphics.html) — Run browser graphics comparisons using the shared renderer fixture.
- [browser-player-test.mjs](../../scripts/browser-player-test.mjs), [browser-player.html](../../scripts/browser-player.html), [browser-arena.html](../../scripts/browser-arena.html) — Drive browser input and inspect rendered game state for player and arena checks.
- [BrowserExportTests.cs](../../tests/Woorf.Cli.Tests/Browser/BrowserExportTests.cs) — Verify project-root handling, package contents and rejection of escaping paths.

## Stored observations

- [backend-readiness.luau](../api-audit/probes/backend-readiness.luau) — Runs the selected backend workload. [Readiness audit](../backend-api-readiness.md) explains the historical snapshots and their scope.
- [bounds.luau](../brickbattle-physics/bounds.luau), [threshold.luau](../brickbattle-physics/threshold.luau), [diag.luau](../brickbattle-physics/diag.luau), [edge.luau](../brickbattle-physics/edge.luau) — Record inclusion boundaries for isolated boxes. Compare each probe with its sibling JSON.
- [free.luau](../brickbattle-physics/free.luau), [sizes.luau](../brickbattle-physics/sizes.luau), [r4.luau](../brickbattle-physics/r4.luau), [density.luau](../brickbattle-physics/density.luau) — Record motion for varying size, radius and mass.
- [snap.luau](../brickbattle-physics/snap.luau), [weld.luau](../brickbattle-physics/weld.luau), [tower.luau](../brickbattle-physics/tower.luau) — Record connected-body and tower behavior. Read [measurement conditions](../brickbattle-physics/README.md) before interpreting the results.
