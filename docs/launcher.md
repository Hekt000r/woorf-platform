# Woorf developer launcher

Run `./woorf` in PowerShell or `node woorf.mjs` from the repository root. Both
use the same Node.js 22+ entry point. No npm install or global setup is needed.
Desktop builds use the [.NET and native build tools](../README.md#build-and-run).
Browser publication uses PowerShell 7 and the [WebAssembly toolchain](browser.md).

## Interactive use

With a terminal attached, no arguments opens the menu. Choose **Change project**
to switch games. Use ↑ and ↓ or J and K, Home and End, Enter to choose,
Esc to go back and Q to exit. The selected project stays active for the session.
The menu prints the corresponding command before executing it. Test suites are
repo-wide or explicitly named for a game, independent of the current selection.

Choose **Import .rbxl/.rbxlx** and enter the place file path and a new project
directory. Leave either prompt blank to cancel. A successful import selects
the project for this session. To reopen it later, use `./woorf play ./ImportedPlace`
with your destination path. See [place import](project-format.md#importing-a-roblox-place)
for supported formats and compatibility warnings.

## Commands

| Task | PowerShell |
| --- | --- |
| List discovered games and suites | `./woorf list` |
| Import a place | `./woorf import "./My Place.rbxlx" ./ImportedPlace` |
| Build desktop and test binaries | `./woorf build` |
| Run a standalone script | `./woorf run examples/hello.luau` |
| Play a game | `./woorf play brickbattle` |
| Start two players | `./woorf play obby --clients 2` |
| Capture a frame | `./woorf play obby --hidden --frames 120 --capture artifacts/obby.bmp` |
| Inspect a scene | `./woorf render graphics-showcase` |
| Run the main integration suite | `./woorf test` |
| Run the Brickbattle tools and bridge checks | `./woorf test brickbattle` |
| Run one suite | `./woorf test character-controller` |
| Filter only Luau integration cases | `./woorf test --case "Explosion"` |
| Check the launcher itself | `./woorf test launcher` |

The default game is `brickbattle-play` when available, otherwise `examples/obby`.
You can use example names or pass a project directory directly. Paths resolve
from the repository root, even when you call the launcher from another folder.

Desktop runs and tests do an incremental build by default. An initial build
configures CMake and restores missing test project assets. Use `--release` for
Release binaries. Use `--no-build` only when the selected configuration is
already current. The launcher forwards additional engine arguments after
`--` for play, render and run. Quote the separator as `'--'` in PowerShell.

## Browser workflow

- `./woorf web obby` builds the engine and game, then serves the local site.
- `./woorf build web obby` publishes without starting a server.
- `./woorf serve obby --port 8080` starts a previously published game.
- `./woorf refresh obby` replaces just the exported game data. Run this in
  another terminal after project edits and reload the tab. Rebuild after engine changes.
- `./woorf test obby-browser`, `./woorf test arena-browser` and
  `./woorf test brickbattle-browser` use previously published builds of
  Obby, Last Platform and Brickbattle respectively. The Brickbattle check uses Chrome.

The output is `artifacts/browser-<game>/wwwroot`. The server listens on
127.0.0.1, port 8000 by default. Open the printed URL. Press Q or Ctrl+C to stop.

## Agent usage

```sh
node woorf.mjs list --json
node woorf.mjs build web brickbattle --dry-run --json
node woorf.mjs test brickbattle --json
node woorf.mjs run examples/hello.luau --no-build --json
```

Explicit commands never open the menu. Without a terminal, an empty invocation
prints help. Use `--dry-run` to inspect the plan with no build or game execution.
For finite commands, `--json` emits one JSON object on stdout. Read `exitCode`
and, on failure, `error`. Planned steps have `file` and `args`. Executed steps
include `exitCode`, `durationMs`, `stdout` and `stderr`. Execution stops at the
first failure. Later steps have no exit code. The internal `serve` step runs in
the launcher process. Live servers use streaming output and accept JSON only in dry runs.

Exit status is 0 for success, 2 for invalid launcher arguments, 1 for launch
failures or empty test filters, and otherwise the failing child process status.
Use `--help` for the option summary.
