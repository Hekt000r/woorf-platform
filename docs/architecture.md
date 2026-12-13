# Woorf architecture and goals

## Vision and requirements

Woorf is a Roblox Studio and game runtime alternative. Creating a game should feel
familiar to Roblox developers while giving creators control over where games run.

- Implement the engine in C# and embed the official Luau compiler and VM.
- Preserve familiar Roblox scripting and observable API behavior.
- Design for multiple platforms, with browser/WASM and standalone delivery as goals.
- Eventually provide a familiar Studio-style editor.
- Establish backend/runtime APIs before concentrating on rendering or editor work.
- Aim for 99% compatibility, with the scope and denominator still to be defined.

## Cross-platform architecture requirement

The entire engine must stay as close to platform-neutral, reusable C# as possible.
Only tiny native/browser shims are allowed for platform integration: windows,
graphics-context creation, device input, resource uploads, draw submission and
unavoidable operating-system interop. The official Luau VM remains a shared native
dependency; it does not justify separate gameplay implementations.

Simulation, character control, animation state and timing, camera behavior, scene
composition, GUI layout and rendering policy must have one shared implementation.
Do not implement browser-specific or native-specific versions of those behaviors,
copy engine code into a host, or patch a shared bug inside a platform adapter.
Adapters must translate platform events/data into the shared contracts.

Different frame rates, clocks, suspension/resume and runtime execution costs must
not change engine behavior. Reproduce platform discrepancies with shared behavioral
tests and actual affected-platform tests, then fix the shared assumption or the
adapter contract. Passing native tests alone does not establish browser correctness.
This is an architectural requirement, not a measured percentage of source code.

## Compatibility approach

Compatibility means observable behavior: types, defaults, results, errors, events
and scheduling where applicable. API names alone do not establish compatibility.
The [readiness audit](backend-api-readiness.md) pins an official creator-docs
revision and inventories 930 selected symbols. This is a documentation subset,
not a complete Engine API dump, engine-build pin or global compatibility percentage.

Maintain explicit implementation limits and extend local behavior tests with each
feature. Do not add a Studio behavior-comparison harness. Keep engine state and
behavior in C# with native and Luau glue for VM integration and scheduling.

## Representative backend workload

The [headless round game](../examples/round-game/README.md) combines persistent test
profiles and currency, tagged inventory, teams, a Heartbeat-driven round, validated
remote requests, joins/leaves and shutdown saves. Its acceptance test runs separate
server/client processes, completes a round, restarts the server and verifies saved
currency, completed rounds and inventory. It uses two saved local credentials and
reverses connection order after restart to prove profile ownership. There is one round per server session. Broader game
support, external account identity and distributed session ownership still need work.

Characters and physics are runtime requirements for games that use them, even
while backend APIs remain the immediate priority. VM budgets, inbound limits, atomic
local updates and credential reconnect are now implemented; see [runtime hardening](runtime-hardening.md). TLS, external
accounts, memory quotas and sustained-load qualification remain production gates.

## Open decisions

- Define the 99% scope: runtime, Studio/plugin APIs, deprecated behavior, hosted
  services, overloads and behavioral cases.
- Extend place import coverage and define asset handling for more game dependencies.
- Select standalone targets and packaging strategy, including browser distribution.
- Define production hosting, stable authenticated identity and service adapters for
  assets, persistence, purchases, moderation and matchmaking.
- Extend the custom OpenGL renderer and choose editor technology when that milestone begins. The first Win32/WGL window host is Windows-only; other graphics hosts remain future work. Physics is custom managed C# by explicit user preference; broader simulation features remain future work.
- Decide licensing and dependency constraints.
