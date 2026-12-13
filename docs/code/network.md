# Endpoints, replication and storage

[Guide index](../README.md) · [Client/server behavior](../client-server.md) · [Socket protocol](../socket-transport.md) · [Multiplayer play](../multiplayer-play.md)

## Follow a joining player

- [IRuntimeHost.cs](../../src/Woorf.Engine/Networking/IRuntimeHost.cs), [RuntimeEndpoint.cs](../../src/Woorf.Engine/Networking/RuntimeEndpoint.cs) — Define host operations and the state owned by each participant. Each endpoint gets a graph and VM. Do not pass a server instance directly to a client script.
- [LocalNetworkHost.cs](../../src/Woorf.Engine/Networking/LocalNetworkHost.cs), [LocalNetworkHost.Lifecycle.cs](../../src/Woorf.Engine/Networking/LocalNetworkHost.Lifecycle.cs) — Start authority, join players, initialize clients and disconnect failed joins. Inspect Dispose when a failure is visible only at shutdown.
- [LocalNetworkHost.Play.cs](../../src/Woorf.Engine/Networking/LocalNetworkHost.Play.cs), [LocalPlayHost.cs](../../src/Woorf.Engine/Networking/LocalPlayHost.cs) — Interactive play pumps work one frame at a time. The preview host exposes the client graph but forwards character input to authority.
- [ClientStartup.cs](../../src/Woorf.Engine/Networking/ClientStartup.cs), [GuiStartupLifecycle.cs](../../src/Woorf.Engine/Networking/GuiStartupLifecycle.cs) — Clone starter templates into player-owned containers. Check startup and respawn separately when a HUD duplicates or disappears.
- [RemoteMessage.cs](../../src/Woorf.Engine/Networking/RemoteMessage.cs), [RemoteValues.cs](../../src/Woorf.Engine/Networking/RemoteValues.cs) — Queue messages and translate arguments across graph identities. Check references inside tables as well as direct arguments.
- [InboundBudget.cs](../../src/Woorf.Engine/Networking/InboundBudget.cs), [ToolState.cs](../../src/Woorf.Engine/Networking/ToolState.cs) — Enforce per-endpoint message limits and carry equipment state respectively.
- [NetworkBindings.cs](../../src/Woorf.Engine/Scripting/NetworkBindings.cs) — Map script calls onto the active host. Inspect sender role before debugging transport.
- [NetworkProjectTests.cs](../../tests/Woorf.Cli.Tests/Networking/NetworkProjectTests.cs), [NetworkIsolationCases.cs](../../tests/Woorf.Cli.Tests/Networking/NetworkIsolationCases.cs), [NetworkValueCases.cs](../../tests/Woorf.Cli.Tests/Networking/NetworkValueCases.cs) — Exercise separate client environments, payload conversion and cross-client isolation.
- [PlayerLifecycleCases.cs](../../tests/Woorf.Cli.Tests/Networking/PlayerLifecycleCases.cs), [NetworkLifecycleTests.cs](../../tests/Woorf.Cli.Tests/Networking/NetworkLifecycleTests.cs), [RemoteFunctionCases.cs](../../tests/Woorf.Cli.Tests/Networking/RemoteFunctionCases.cs) — Check joins, departure and outstanding remote calls.
- [BackendNetworkCases.cs](../../tests/Woorf.Cli.Tests/Scripting/BackendNetworkCases.cs) — Verify service behavior across endpoints.

## When a field disappears

First compare authority and the local replica. If both agree but TCP differs, inspect wire capture, patch generation and application. A change to a referenced object can invalidate a different node, including the model owning a moved primary part.

- [ReplicaMap.cs](../../src/Woorf.Engine/Networking/Replication/ReplicaMap.cs), [ReplicaState.cs](../../src/Woorf.Engine/Networking/Replication/ReplicaState.cs) — Maintain bidirectional identity for visible instances and compare local snapshots. Parent changes can alter visibility of an entire subtree.
- [ReplicatedBackendState.cs](../../src/Woorf.Engine/Networking/Replication/ReplicatedBackendState.cs), [ReplicatedCharacterState.cs](../../src/Woorf.Engine/Networking/Replication/ReplicatedCharacterState.cs), [ReplicatedPhysicsState.cs](../../src/Woorf.Engine/Networking/Replication/ReplicatedPhysicsState.cs) — Capture service values, avatar state and physical state. Add both capture and apply behavior for a new replicated property.
- [ReplicatedGuiState.cs](../../src/Woorf.Engine/Networking/Replication/ReplicatedGuiState.cs), [ReplicatedSkyState.cs](../../src/Woorf.Engine/Networking/Replication/ReplicatedSkyState.cs) — Carry graphical state separately from the underlying hierarchy.
- [ReplicatedJointState.cs](../../src/Woorf.Engine/Networking/Replication/ReplicatedJointState.cs) translates endpoints, offsets and enabled state. [PhysicsTouchReplicationTests.cs](../../tests/Woorf.Cli.Tests/Physics/PhysicsTouchReplicationTests.cs) checks local and wire visibility changes and joint removal.
- [WireGraph.cs](../../src/Woorf.Engine/Networking/Replication/WireGraph.cs), [WireGraph.Tracking.cs](../../src/Woorf.Engine/Networking/Replication/WireGraph.Tracking.cs) — Track authority mutations, dependent references, node identifiers and revisions for transport. Inspect full scans when incremental updates become expensive.
- [WireGraph.Characters.cs](../../src/Woorf.Engine/Networking/Replication/WireGraph.Characters.cs), [WireValue.cs](../../src/Woorf.Engine/Networking/Replication/WireValue.cs) — Reconnect character references and translate typed payloads across the wire.
- [ReplicationUpdates.cs](../../src/Woorf.Engine/Networking/Replication/ReplicationUpdates.cs) — Compare the per-peer baseline to current nodes and emit additions, changed properties and removals.
- [DirtyReplicationTests.cs](../../tests/Woorf.Cli.Tests/Networking/DirtyReplicationTests.cs), [AutomaticPivotReplicaTests.cs](../../tests/Woorf.Cli.Tests/Networking/AutomaticPivotReplicaTests.cs) — Verify incremental capture and model pivots after descendant edits.
- [GuiReplicationTests.cs](../../tests/Woorf.Cli.Tests/Gui/GuiReplicationTests.cs), [GuiStartupTests.cs](../../tests/Woorf.Cli.Tests/Gui/GuiStartupTests.cs) — Check the distinction between replicated UI and player-local startup copies.
- [CharacterReplicationTests.cs](../../tests/Woorf.Cli.Tests/Characters/CharacterReplicationTests.cs), [CharacterNetworkTests.cs](../../tests/Woorf.Cli.Tests/Characters/CharacterNetworkTests.cs) — Compare local and TCP movement, avatar identity and lifecycle.

## TCP lifetime and backpressure

- [SocketTransport.cs](../../src/Woorf.Engine/Networking/Transport/SocketTransport.cs), [SocketRuntime.Server.cs](../../src/Woorf.Engine/Networking/Transport/SocketRuntime.Server.cs), [SocketRuntime.Client.cs](../../src/Woorf.Engine/Networking/Transport/SocketRuntime.Client.cs) — Start the endpoint, negotiate state and process packets. The server owns the project. Connecting clients receive a graph.
- [SocketPeer.cs](../../src/Woorf.Engine/Networking/Transport/SocketPeer.cs), [SocketWrites.cs](../../src/Woorf.Engine/Networking/Transport/SocketWrites.cs) — Stage outbound frames and retain partial-write offsets. Check deferred queues and byte budgets if a slow peer stalls another player.
- [SocketTransportMetrics.cs](../../src/Woorf.Engine/Networking/Transport/SocketTransportMetrics.cs) — Distinguish queued bytes from sent bytes and track full scans, captured nodes and overload disconnects.
- [SocketRuntime.Play.cs](../../src/Woorf.Engine/Networking/Transport/SocketRuntime.Play.cs), [SocketPlayClient.cs](../../src/Woorf.Engine/Networking/Transport/SocketPlayClient.cs) — Expose the client game after handshake and pump viewer traffic without running a second simulation.
- [ClientCredential.cs](../../src/Woorf.Engine/Networking/Transport/ClientCredential.cs), [ServerIdentities.cs](../../src/Woorf.Engine/Networking/Transport/ServerIdentities.cs) — Pair a saved client identity with server-issued state across reconnects. Keep identity files out of exports and logs.
- [SocketTestClient.cs](../../tests/Woorf.Cli.Tests/Networking/SocketTestClient.cs), [SocketProtocolTests.cs](../../tests/Woorf.Cli.Tests/Networking/SocketProtocolTests.cs), [SocketTransportTests.cs](../../tests/Woorf.Cli.Tests/Networking/SocketTransportTests.cs) — Drive real socket sessions and check packet handling and end-to-end outcomes.
- [SocketMetricsTests.cs](../../tests/Woorf.Cli.Tests/Networking/SocketMetricsTests.cs), [SocketBackpressureTests.cs](../../tests/Woorf.Cli.Tests/Networking/SocketBackpressureTests.cs), [InboundLimitTests.cs](../../tests/Woorf.Cli.Tests/Networking/InboundLimitTests.cs) — Exercise transport counters, slow readers and inbound limits independently.
- [StableIdentityTests.cs](../../tests/Woorf.Cli.Tests/Networking/StableIdentityTests.cs) — Check identity across reconnects and changed connection order.

## Local persistence

- [BackendBindings.Persistence.cs](../../src/Woorf.Engine/Scripting/Backend/BackendBindings.Persistence.cs) — Resolve server-only store handles by name and scope. Update callbacks cannot nest store operations.
- [LocalDataStore.cs](../../src/Woorf.Engine/Persistence/LocalDataStore.cs) — Owns local durable values and update coordination. Keep test stores isolated from the working project's data.
- [BackendPersistenceTests.cs](../../tests/Woorf.Cli.Tests/Scripting/BackendPersistenceTests.cs) — Verify durable state across shutdown and cleanup after scripts are removed.
- [ReferenceGameTests.cs](../../tests/Woorf.Cli.Tests/Examples/ReferenceGameTests.cs) — Run the round-game fixture across server restarts and check profile ownership. The same executable provides the reference host entry point.
