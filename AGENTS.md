# Working on Woorf

This file applies across the repository. Start with [HANDOFF.md](HANDOFF.md)
for current paths and limits. Use [README.md](README.md) for prerequisites.

## Documentation-first navigation

Before searching the codebase to understand a feature, **read the
[documentation index](docs/README.md) and the relevant subsystem guide**.
Follow its links to the behavior reference, API comments, implementation and tests.

Use targeted searches to find callers, verify dependencies or fill gaps. Broaden
the search only when the guides and targeted checks leave a question unresolved.
Verify actual behavior against the source and behavioral tests. If relevant
documentation is missing, stale or inaccurate, correct it in the same task.

## Before editing

1. Run `git status --short`. Preserve existing edits, untracked games, fixtures and local data.
   Include new files when reviewing moves. A tracked deletion can have an untracked replacement.
2. Use the guide's links to trace the behavior from its host through the shared
   library to an existing test.
3. Reproduce the bug or establish a passing baseline for a refactor. For changed
   behavior, write a test, see it fail for the intended reason, implement the fix,
   then simplify while it stays green.

## Where behavior belongs

- Keep simulation, scheduling, physics, replication and instance state in
  `Woorf.Engine`. Keep the managed solver portable. Place game rules in Luau projects.
- Share camera, posing and world composition through `Woorf.Presentation`.
  Share draw preparation, meshes and shader policy through `Woorf.Graphics`.
  Limit platform code to input, clocks, windowing, uploads, draw calls and OS interop.
- Trace binding changes through instance metadata, Luau dispatch, the native bridge
  and any replication or import codecs that carry the value. Preserve the logical
  names of embedded scripts when changing `Scripting/` or the engine project file.
- For compatibility work, check official Roblox documentation and test observable
  defaults, return values, errors, event order and yielding. Record unsupported cases.
  Keep historical audit snapshots intact. Do not add a Studio comparison harness.
- Keep `vendor/luau` upstream. Treat `build/`, `artifacts/`, `.local/`, `bin/`,
  `obj/` and `.woorf/` as generated or private state. Never include local credentials
  or saved player data in examples, exports or test fixtures.

## Code and documentation

Follow existing C# naming, nullable annotations and namespace boundaries.
Use verbs for actions and predicates for booleans. Keep methods focused and
within 70 lines, and aim for files under 350 lines. Group related files by feature.
Prefer composition and existing helpers. Avoid adding dependencies for routine work.

Document new or changed public contracts with C# `///` XML comments. Put the
observable effect in `<summary>`. Explain units, ownership, mutation and ordering
when callers rely on them. Use `<param>` for each argument, `<returns>` for
results, `<exception cref="...">` for expected failures and `<remarks>` for
lifecycle constraints. Link symbols with `<see cref="..."/>`. Use ordinary comments
for non-obvious implementation decisions. See [LuauRuntime.cs](src/Woorf.Engine/LuauRuntime.cs).

[src/Directory.Build.props](src/Directory.Build.props) emits XML beside managed
assemblies. Missing public documentation (CS1591) fails the build. Keep
inherited contracts on their base member and use `<inheritdoc/>` only for
unchanged semantics. Document record parameters on the record declaration.
Check changes with `dotnet build Woorf.slnx --no-restore -warnaserror` and
`dotnet build src/Woorf.Browser --no-restore -warnaserror` for the browser.
See Microsoft's [C# XML tags](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/xmldoc/recommended-tags)
and [SDK documentation settings](https://learn.microsoft.com/en-us/dotnet/core/project-sdk/msbuild-props#generatedocumentationfile).

## Build and verify

Run from the repository root. Node.js 22+ drives the launcher without npm dependencies.
Use `node woorf.mjs list --json` for available names and `--dry-run` to inspect a plan.

| Change | Verification |
| --- | --- |
| First build or native bridge | `node woorf.mjs build` builds native Luau before .NET. See [manual setup](README.md#build-and-run). |
| Managed desktop | `dotnet build Woorf.slnx --no-restore` after restore and native build |
| Script behavior | `node woorf.mjs test --case "prints hello world" --no-build` with a matching case name |
| Full default integration suite | `dotnet run --project tests/Woorf.Cli.Tests --no-build` |
| Windows rendering | `node woorf.mjs test graphics` on a graphics-capable desktop |
| Browser | `node woorf.mjs build web obby` then `node woorf.mjs test obby-browser`. See [browser setup](docs/browser.md). |
| Launcher | `node --test scripts/woorf/launcher.test.mjs` |

Use `--no-build` only with current binaries. The test project is an executable.
`dotnet test` does not run it. A case filter selects script cases only.
Register new checks in [the runner](tests/Woorf.Cli.Tests/Runner) and expose
optional commands in [Program.cs](tests/Woorf.Cli.Tests/Program.cs) and
[commands.mjs](scripts/woorf/commands.mjs) as appropriate.

Test real behavior at the public boundary with independent expected values.
Avoid assertions about source text, helper internals or mock calls. Verify affected
hosts for parity changes. Report what ran, failures and any platform left unverified.

## Documentation review before completing every task

1. Compare the final diff and untracked files with the [guide index](docs/README.md).
   Add, move or remove source links in `docs/code/` with the code. Explain
   responsibility and the related behavior test. Link new guides from the index.
2. Recheck API comments and topic references against actual behavior, including
   defaults, units, failure modes, commands and platform limits. Keep each fact
   in one authoritative location and link to it. Leave unaffected text alone.
3. Update README for setup changes, HANDOFF for paths, capabilities and open
   limitations, and this file for workflow or verification changes. Maintain
   one root AGENTS.md and one root HANDOFF.md.
4. Run `node scripts/check-docs.mjs` from the checkout and compile affected C#
   projects. Fix stale links and compiler diagnostics. Review meaning manually.
   Report any check that could not run. Do not commit generated XML or build output.
