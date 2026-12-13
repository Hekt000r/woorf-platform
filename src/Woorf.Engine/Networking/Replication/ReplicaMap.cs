using Woorf.Engine.DataModel;

namespace Woorf.Engine.Networking;

internal sealed class ReplicaMap : IDisposable
{
    private readonly DataModel.DataModel server;
    private readonly DataModel.DataModel client;
    private readonly Dictionary<Instance, Instance> replicas = [];
    private readonly Dictionary<Instance, Instance> originals = [];
    private readonly Dictionary<Instance, ReplicaState> snapshots = [];
    private readonly HashSet<Instance> dirty = [];
    private HashSet<Instance> visibleInstances = [];
    private bool isHierarchyDirty = true;

    internal ReplicaMap(DataModel.DataModel server, DataModel.DataModel client)
    {
        this.server = server;
        this.client = client;
        server.DescendantMutated += OnMutation;
    }

    internal Instance? ToClient(Instance instance) => visibleInstances.Contains(instance) ? replicas.GetValueOrDefault(instance) : null;
    internal Instance? ToServer(Instance instance) => originals.TryGetValue(instance, out var original) && visibleInstances.Contains(original) ? original : null;

    private void OnMutation(Instance instance, string property)
    {
        if (property == "Parent") isHierarchyDirty = true;
        dirty.Add(instance);
        if (!isHierarchyDirty && instance is BasePart && property is "CFrame" or "Size")
        {
            foreach (var model in instance.GetAncestors().OfType<Model>())
                if (model.HasAutomaticWorldPivot) dirty.Add(model);
        }
    }

    internal void Synchronize()
    {
        if (!isHierarchyDirty)
        {
            foreach (var source in dirty)
            {
                if (!visibleInstances.Contains(source)) continue;
                if (source.IsDestroyed) { isHierarchyDirty = true; break; }
                Apply(source);
                ApplyCharacterReference(source);
            }
            if (!isHierarchyDirty) { dirty.Clear(); return; }
        }
        var visible = server.GetChildren().Where(root => root.ClassName is
            "Workspace" or "ReplicatedStorage" or "ReplicatedFirst" or "Players" or "Teams" or "Lighting" or "StarterPack")
            .SelectMany(root => root.GetDescendants(static instance => instance is Camera).Prepend(root)).ToArray();
        var current = visible.ToHashSet();
        visibleInstances = current;
        foreach (var source in visible) EnsureReplica(source);
        foreach (var source in visible)
        {
            if (!snapshots.ContainsKey(source)) continue;
            // A visibility change can affect references and automatic model pivots.
            if (source is not (Model or Player or ValueObject or RigidJoint) && !dirty.Contains(source)) continue;
            Apply(source);
        }
        foreach (var source in visible.OfType<Player>())
        {
            var player = (Player)replicas[source];
            if (player.Character is { } character && ToServer(character) is null) player.Character = null;
        }
        foreach (var source in replicas.Keys.Where(source => !current.Contains(source)).ToArray())
        {
            var replica = replicas[source];
            if (!replica.IsDestroyed) replica.Destroy();
            replicas.Remove(source);
            originals.Remove(replica);
            snapshots.Remove(source);
        }
        foreach (var source in visible)
            if (!snapshots.ContainsKey(source)) Apply(source);
        foreach (var source in visible.OfType<Player>()) ApplyCharacterReference(source);
        dirty.Clear();
        isHierarchyDirty = false;
    }

    private void ApplyCharacterReference(Instance source)
    {
        if (source is Player)
            snapshots[source].CharacterState?.ApplyReference((Player)replicas[source], ToClient);
    }

    private void EnsureReplica(Instance source)
    {
        if (replicas.ContainsKey(source)) return;
        var replica = source.Parent == server ? client.GetService(source.ClassName) : Instance.CreateRuntime(source.ClassName);
        if (source is Player player) ((Player)replica).UserId = player.UserId;
        replicas.Add(source, replica);
        originals.Add(replica, source);
    }

    private void Apply(Instance source)
    {
        if (!replicas.TryGetValue(source, out var replica) || replica.IsDestroyed) return;
        var next = ReplicaState.Capture(source);
        var previous = snapshots.GetValueOrDefault(source);
        if (previous is null || previous.Name != next.Name) replica.Name = next.Name;
        if (previous is null || previous.Parent != next.Parent)
            replica.Parent = source.Parent == server ? client : replicas.GetValueOrDefault(source.Parent!);
        if (previous is null || previous.Archivable != next.Archivable) replica.Archivable = next.Archivable;
        next.ApplyValues(replica, previous, ToClient);
        snapshots[source] = next with { Backend = next.Backend?.ResolveReferences(ToClient) };
    }

    public void Dispose() => server.DescendantMutated -= OnMutation;
}
