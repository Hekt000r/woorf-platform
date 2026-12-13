# Woorf documentation

Start with the symptom or task below. Each source guide links implementation
files and companion tests. Follow the behavior references for supported APIs
and limitations. For commands use [setup](../README.md) and the [launcher](launcher.md).
For project status use [HANDOFF](../HANDOFF.md). For change rules use [AGENTS](../AGENTS.md).

## Find the code

| Task or symptom | Source guide | Behavior references |
| --- | --- | --- |
| A project will not load, a script never wakes up, or VM startup fails | [Runtime, import and native bridge](code/runtime.md) | [Project format](project-format.md), [scheduler](scheduler.md), [hardening](runtime-hardening.md) |
| A property is missing, a clone loses data, a pivot drifts or sound stops | [Instances, values and script APIs](code/model.md) | [Compatibility](runtime-compatibility.md), [backend APIs](backend-apis.md), [spatial types](spatial-types.md), [CFrame](cframe.md), [pivots](pivots.md), [bounds](bounds.md) |
| A client sees stale data, a remote hangs or a saved identity changes | [Endpoints, replication and storage](code/network.md) | [Client/server](client-server.md), [TCP](socket-transport.md), [multiplayer play](multiplayer-play.md) |
| A part passes through a collider, a touch is missing or an avatar fails to spawn | [Simulation and characters](code/simulation.md) | [Physics](physics.md), [characters](characters.md), [input](input.md) |
| A control loses focus, a frame differs across hosts or the camera jumps | [Presentation and platform adapters](code/presentation.md) | [GUI](gui.md), [graphics](graphics.md), [performance](graphics-performance.md), [sky](skybox.md), [browser](browser.md) |
| A build, test flag, browser export or launcher command fails | [Build and test entry points](code/projects.md) | [Launcher options](launcher.md), [browser setup](browser.md) |
| A bug needs a smaller project or a game-specific reproduction | [Examples and fixtures](code/examples.md) | [Import format](project-format.md), [measurement notes](brickbattle-physics/README.md) |

[Architecture and goals](architecture.md) explains ownership boundaries.
The [readiness audit](backend-api-readiness.md) records a historical sample.
Use the linked implementation and tests to determine current support.

## Search without a build

Open a source file from a guide or use these commands from the repository root.
Search by symbol first, then follow the associated test and its registration.
A partial class can span several files.

```powershell
rg -n -i 'pivot|bounds' docs/code
rg -n 'GetPivot\(' src/Woorf.Engine tests/Woorf.Cli.Tests
rg -n -B 5 'public .*GetPivot\(' src/Woorf.Engine
```

For example, a model pivot that changes locally but stays stale on a client
crosses three boundaries. Start at [Model.GetPivot](../src/Woorf.Engine/DataModel/World/Model.cs),
check [replica invalidation](../src/Woorf.Engine/Networking/Replication/ReplicaMap.cs)
and read the [automatic pivot regression](../tests/Woorf.Cli.Tests/Networking/AutomaticPivotReplicaTests.cs).
For a TCP-only symptom follow the wire graph in the [network guide](code/network.md).

## Read the C# reference

The source of truth for a public managed contract is its adjacent `///` comment.
Hover over a symbol in a C# editor or read the source directly. The compiler writes
XML alongside each assembly. For example, after the [desktop build](../README.md#build-and-run)
this PowerShell query lists all engine pivot entries, including overloads.

```powershell
$api = [xml](Get-Content -Raw src/Woorf.Engine/bin/Debug/net9.0/Woorf.Engine.xml)
$api.doc.members.member | Where-Object { $_.name -match 'Pivot' } |
    Select-Object name, summary, returns
```

Use the matching configuration and assembly name under
`src/<project>/bin/<configuration>/net9.0/`. XML is generated locally and
excluded from version control. Record parameters are documented on the type.
Overrides can reference a base contract through `<inheritdoc/>`. The CLI uses
internal entry points, so look in the runtime guide for CLI behavior.

## Keep it current

- Describe source ownership and tests once in a guide under `docs/code/`.
  Use relative Markdown links to files. Update the relevant behavior reference
  for user-visible changes and the adjacent C# comment for API changes.
- Run `node scripts/check-docs.mjs` in a Git checkout. It checks local Markdown
  paths and source links for tracked and untracked first-party code and build
  files. It skips ignored output and third-party sources. It does not evaluate
  prose accuracy, heading anchors or external URLs.
- Build with warnings as errors as described in [AGENTS.md](../AGENTS.md).
  Both desktop and browser builds enforce public XML coverage. Keep generated
  artifacts, imported game data and [upstream Luau](../vendor/LUAU.md) separate
  from first-party source documentation.
