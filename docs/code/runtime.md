# Runtime, project loading and the VM

[Guide index](../README.md) · [Project format](../project-format.md) · [Scheduling](../scheduler.md) · [Hardening](../runtime-hardening.md)

## From disk to a running session

- [Program.cs](../../src/Woorf.Cli/Program.cs), [SocketCli.cs](../../src/Woorf.Cli/SocketCli.cs) — Choose import, viewer, transport or headless execution. Preserve distinct argument, execution and success statuses.
- [ProjectLoader.cs](../../src/Woorf.Engine/Projects/ProjectLoader.cs), [LoadedProject.cs](../../src/Woorf.Engine/Projects/LoadedProject.cs) — Resolve the manifest root before walking sorted service folders. Loading builds a mutable graph. Reload before an independent run.
- [ProjectInstances.cs](../../src/Woorf.Engine/Projects/ProjectInstances.cs) — Rehydrate the flat instance data alongside filesystem scripts. Check instance identity and reference restoration when an imported place loses links.
- [RobloxPlaceImporter.cs](../../src/Woorf.Engine/Projects/Import/RobloxPlaceImporter.cs) — Detect binary input by magic bytes. Convert into staging, validate with the regular loader and only then move to a new destination.
- [RobloxBinaryPlace.cs](../../src/Woorf.Engine/Projects/Import/RobloxBinaryPlace.cs), [RobloxLz4.cs](../../src/Woorf.Engine/Projects/Import/RobloxLz4.cs) — Read binary chunks and decompress payloads before interpreting their properties.
- [RobloxBinaryProperties.cs](../../src/Woorf.Engine/Projects/Import/RobloxBinaryProperties.cs), [RobloxXmlProperties.cs](../../src/Woorf.Engine/Projects/Import/RobloxXmlProperties.cs) — Decode format-specific property values. Compare both paths before extending supported types.
- [ProjectTests.cs](../../tests/Woorf.Cli.Tests/Projects/ProjectTests.cs), [ProjectValidationTests.cs](../../tests/Woorf.Cli.Tests/Projects/ProjectValidationTests.cs), [RobloxImportTests.cs](../../tests/Woorf.Cli.Tests/Projects/RobloxImportTests.cs) — Exercise script environments, invalid hierarchies and conversion through actual project inputs.

## One clock per session

- [LuauRuntime.cs](../../src/Woorf.Engine/LuauRuntime.cs) — Owns the headless lifetime. Script startup failure skips draining. Shutdown can turn a successful run into a failure.
- [IRuntimeClock.cs](../../src/Woorf.Engine/Scheduling/IRuntimeClock.cs), [MonotonicClock.cs](../../src/Woorf.Engine/Scheduling/MonotonicClock.cs) — Supply elapsed seconds and deadline waits. Tests can substitute a clock that advances without sleeping.
- [LuauSession.cs](../../src/Woorf.Engine/Scripting/LuauSession.cs) — Owns native handles, callbacks, lifecycle, physics and sound. Start with Step for ordering and Dispose for shutdown deadlines.
- [ScriptLifecycle.cs](../../src/Woorf.Engine/Scripting/ScriptLifecycle.cs), [ScriptLifecycle.luau](../../src/Woorf.Engine/Scripting/ScriptLifecycle.luau) — Track eligibility across hierarchy and context changes. Synchronize again after spawning because character scripts may have appeared.
- [Scheduler.luau](../../src/Woorf.Engine/Scripting/Scheduler.luau) — Coordinates yielding work, resumptions and task queues within one VM. The initialization order is explicit in LuauSession.InitializeScheduler.
- [ScriptInstance.cs](../../src/Woorf.Engine/DataModel/ScriptInstance.cs), [RunService.cs](../../src/Woorf.Engine/DataModel/RunService.cs) — Store execution eligibility and expose endpoint role and frame signals.
- [RuntimeClockTests.cs](../../tests/Woorf.Cli.Tests/Scripting/RuntimeClockTests.cs), [RuntimeSafetyCases.cs](../../tests/Woorf.Cli.Tests/Scripting/RuntimeSafetyCases.cs) — Check deadlines and limits, including failures that must escape the session.
- [SchedulerCases.cs](../../tests/Woorf.Cli.Tests/Scripting/SchedulerCases.cs), [SchedulerProjectTests.cs](../../tests/Woorf.Cli.Tests/Scripting/SchedulerProjectTests.cs), [ScriptLifecycleTests.cs](../../tests/Woorf.Cli.Tests/Scripting/ScriptLifecycleTests.cs) — Cover script yields, interactions between project scripts and removal or restart while work is pending.
- [ModuleCases.cs](../../tests/Woorf.Cli.Tests/Scripting/ModuleCases.cs), [SharedGlobalsTests.cs](../../tests/Woorf.Cli.Tests/Scripting/SharedGlobalsTests.cs) — Distinguish per-script environments, shared state and repeated module loads.

A step checks script lifecycle and character membership, then runs due render callbacks and Stepped. Physics advances before Heartbeat. The native scheduler resumes next. Audio is sampled on both sides of the scheduler because a task can start a clip. A negative deadline means there is no scheduled wakeup. Check pending lifecycle work and frame listeners before treating a session as idle.

## Native boundary

- [CMakeLists.txt](../../native/CMakeLists.txt) — Select the bridge sources and link vendored Luau for desktop or WebAssembly. See [upstream provenance](../../vendor/LUAU.md).
- [LuauBridge.h](../../native/LuauBridge.h), [LuauBridge.cpp](../../native/LuauBridge.cpp) — Define the C ABI and manage VM creation, execution and shutdown. Match exported argument types to managed declarations.
- [CompileSource.h](../../native/CompileSource.h), [ExecutionBudget.cpp](../../native/ExecutionBudget.cpp) — Compile Luau source and constrain execution. A compile error and a runtime interruption take different paths.
- [ModuleBridge.cpp](../../native/ModuleBridge.cpp), [SchedulerBridge.cpp](../../native/SchedulerBridge.cpp) — Connect require and coroutine scheduling to the embedded Luau environment.
- [InstanceBridge.cpp](../../native/InstanceBridge.cpp), [SignalBridge.cpp](../../native/SignalBridge.cpp) — Route userdata access, method dispatch and signal subscriptions back to managed code.
- [ValueBridge.cpp](../../native/ValueBridge.cpp), [Vector3Bridge.cpp](../../native/Vector3Bridge.cpp), [CFrameBridge.cpp](../../native/CFrameBridge.cpp) — Transfer values across the Luau stack. Matrix component order must agree with the managed codecs.
- [ColorBridge.cpp](../../native/ColorBridge.cpp), [GuiValueBridge.cpp](../../native/GuiValueBridge.cpp), [PhysicalPropertiesBridge.cpp](../../native/PhysicalPropertiesBridge.cpp) — Encode specialized script values. Check both construction and readback.
- [StoreBridge.cpp](../../native/StoreBridge.cpp) — Bridge protected store callbacks used during updates.
- [BrowserCallbacks.cpp](../../native/BrowserCallbacks.cpp) — Route callbacks through browser-compatible slots.
- [NativeMethods.cs](../../src/Woorf.Engine/Scripting/Interop/NativeMethods.cs), [NativeValueMethods.cs](../../src/Woorf.Engine/Scripting/Interop/NativeValueMethods.cs) — Match native exports and callback signatures. Rebuild the native target before testing ABI changes.
- [NativeMethods.Font.cs](../../src/Woorf.Engine/Scripting/Interop/NativeMethods.Font.cs), [NativeMethods.Gui.cs](../../src/Woorf.Engine/Scripting/Interop/NativeMethods.Gui.cs), [NativeMethods.Sequence.cs](../../src/Woorf.Engine/Scripting/Interop/NativeMethods.Sequence.cs) — Declare the specialized font, UI and keypoint marshalling paths.
- [NativeCallbackLease.cs](../../src/Woorf.Engine/Scripting/Interop/NativeCallbackLease.cs) — Tie callback registration and release to a browser session. Leaked slots can break later sessions.
- [BrowserCallbackTests.cs](../../tests/Woorf.Cli.Tests/Browser/BrowserCallbackTests.cs) — Exercise callback lifetime and reuse.

## Signals and subscriptions

- [ScriptSignal.cs](../../src/Woorf.Engine/Events/ScriptSignal.cs), [ScriptConnection.cs](../../src/Woorf.Engine/Events/ScriptConnection.cs) — Dispatch a snapshot of listeners. One-shot listeners detach before invocation. Closing a signal prevents future delivery.
- [SignalBindings.cs](../../src/Woorf.Engine/Scripting/SignalBindings.cs) — Translate connections and waits across the native boundary. Check dispatch nesting when callbacks mutate the graph.
- [BindableFunctions.luau](../../src/Woorf.Engine/Scripting/BindableFunctions.luau), [RemoteFunctions.luau](../../src/Woorf.Engine/Scripting/RemoteFunctions.luau) — Coordinate yielding replies. Only remote calls cross endpoint graphs.
- [BindableEvent.cs](../../src/Woorf.Engine/DataModel/Messaging/BindableEvent.cs), [RemoteEvent.cs](../../src/Woorf.Engine/DataModel/Messaging/RemoteEvent.cs), [RemoteFunction.cs](../../src/Woorf.Engine/DataModel/Messaging/RemoteFunction.cs) — Distinguish synchronous local notifications from network events and request/reply endpoints.
- [SignalCases.cs](../../tests/Woorf.Cli.Tests/Scripting/SignalCases.cs), [BindableFunctionTests.cs](../../tests/Woorf.Cli.Tests/Scripting/BindableFunctionTests.cs) — Exercise listener order, disconnection and yielding local callbacks.
