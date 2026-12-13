# Filesystem projects

Run a project directory with:

```sh
dotnet run --project src/Woorf.Cli -- examples/basic-project
```

The directory contains `woorf.project.json`:

```json
{
  "name": "Hello Woorf",
  "root": "src"
}
```

`name` defaults to `Game`; `root` defaults to `src`. The source directory must exist and remain inside the project directory. The manifest does not create an additional Instance. It configures the root `DataModel` exposed to scripts as `game`.

```text
woorf.project.json
src/
  Workspace/
    Scene/
      init.meta.json
  ReplicatedStorage/
    Shared.luau
  ServerScriptService/
    Main.server.luau
  ServerStorage/
  StarterGui/
    Menu.client.luau
```

Top-level source directories identify services. The current supported containers are `Workspace`, `ReplicatedStorage`, `ReplicatedFirst`, `ServerStorage`, `ServerScriptService`, `StarterGui`, `StarterPack`, `StarterPlayer`, `Players`, `RunService`, `CollectionService`, `HttpService`, `Debris`, `DataStoreService`, and `Teams`. Only `Workspace` exists automatically; other supported services are created when loaded or requested through `game:GetService()`.

Nested directories become `Folder` instances named after the directory, except `StarterPlayer/StarterPlayerScripts`, which receives its runtime class. An optional `init.meta.json` inside a directory selects its class:

```json
{ "className": "Model" }
```

Directory classes currently supported are `Folder`, `Model`, and `Configuration`. Only the `className` metadata field is consumed in this milestone. Service directories retain their service class.

| File suffix | Instance class | Instance name example |
| --- | --- | --- |
| `.server.luau` | `Script` | `Main.server.luau` → `Main` |
| `.client.luau` | `LocalScript` | `Menu.client.luau` → `Menu` |
| `.luau` | `ModuleScript` | `Shared.luau` → `Shared` |

The loader reads the complete hierarchy and script sources before execution. The headless runner starts server `Script` instances under `Workspace` or `ServerScriptService` in ordinal source-file path order. Yielding scripts allow later scripts to start; deferred work and timers drain after startup. Each script receives its own global environment and `script` reference while sharing the same C# DataModel. Startup script failures return exit code 1. In server-only mode, server scripts in storage containers and all `LocalScript` instances remain inactive. In --clients or TCP mode, supported StarterPlayerScripts and StarterGui templates start LocalScripts in isolated client VMs; see [client startup](client-server.md). Loaded scripts and clones can start dynamically under the [supported lifecycle rules](runtime-hardening.md#script-lifecycle). ModuleScripts execute on demand through `require(moduleScript)`; see [module behavior](runtime-compatibility.md#modules) and [scheduler behavior](scheduler.md).

Unknown service directories, unsupported directory classes, invalid JSON, duplicate sibling names, and linked source paths produce load errors. Other file types are ignored. Runtime hierarchy edits remain in memory; this milestone does not save them to disk.

The format is specific to woorf. It follows Roblox's [DataModel hierarchy](https://create.roblox.com/docs/reference/engine/classes/DataModel) and [container organization](https://create.roblox.com/docs/projects/data-model), and the CLI can convert Roblox places into this format. Rojo projects are outside the importer scope.


## Importing a Roblox place

From the repository root:

```powershell
dotnet run --project src/Woorf.Cli -- import-roblox ./MyPlace.rbxl ./ImportedPlace
dotnet run --project src/Woorf.Cli -- ./ImportedPlace --play
```

Use a new output directory. The importer accepts XML `.rbxlx` and version-0
binary `.rbxl` with uncompressed or LZ4-compressed chunks. Zstandard-compressed
places need to be saved as `.rbxlx` in Roblox Studio first. Decoding runs in
Woorf without an external tool.

The generated project stores the hierarchy, embedded Luau sources, supported
properties, and references in `src/instances.json`. The standard project loader
and browser exporter read this file. Source names and duplicate Roblox siblings
are preserved. The import validates the generated project without running scripts.

Imported blocks store six SurfaceType values in the optional `surfaces` integer.
From least to most significant, each four-bit field holds the Roblox enum value
for Right, Left, Top, Bottom, Back and Front. Missing fields default to Smooth.
Reimport older places to recover [surface connections](physics.md#legacy-surface-joints).

Read `import-report.json` for skipped services, unsupported properties, and class
substitutions. Meshes, wedges, and unions become box proxies. Other unsupported
nested classes become folders so their children remain accessible. The first enabled
SpawnLocation in Workspace provides the initial spawn point. Terrain voxel data,
Roblox-hosted assets and services, and unimplemented script APIs require adaptation.
The importer preserves source for that adaptation.

[Roblox binary format reference](https://dom.rojo.space/binary.html)
