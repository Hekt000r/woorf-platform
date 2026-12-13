using Woorf.Engine.Events;

namespace Woorf.Engine.DataModel;

/// <summary>Base node in the game hierarchy with identity, metadata and change notifications.</summary>
public partial class Instance
{
    internal event Action<Instance, string>? DescendantMutated;

    private readonly List<Instance> children = [];
    private Instance? parent;
    private string name;
    private bool isArchivable = true;
    private bool isDestroying;
    private bool isChangingParent;
    private int parentVersion;
    private readonly Dictionary<string, ScriptSignal> signals = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ScriptSignal> propertySignals = new(StringComparer.Ordinal);

    internal Instance(string className) { ClassName = className; name = className; }

    /// <summary>Immutable class identifier used by the scripting catalog.</summary>
    public string ClassName { get; }
    internal string ScriptSource { get; set; } = "";
    /// <summary>Child lookup name and component of the full hierarchy path.</summary>
    public string Name
    {
        get => name;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (name == value) return;
            name = value;
            FirePropertyChanged("Name");
        }
    }
    /// <summary>Controls inclusion of this subtree in cloning.</summary>
    public bool Archivable
    {
        get => isArchivable;
        set
        {
            if (isArchivable == value) return;
            isArchivable = value;
            FirePropertyChanged("Archivable");
        }
    }
    /// <summary>Whether destruction has finalized and signals have closed.</summary>
    public bool IsDestroyed { get; private set; }
    /// <summary>Owning node, or null for a detached instance. Reparenting emits hierarchy changes.</summary>
    public Instance? Parent
    {
        get => parent;
        set => SetParent(value);
    }

    /// <summary>Creates a detached instance of a script-constructible class.</summary>
    /// <param name="className">Supported class identifier.</param>
    /// <returns>A new node without a parent.</returns>
    /// <exception cref="InvalidOperationException">The class is unknown or reserved for runtime construction.</exception>
    public static Instance Create(string className)
    {
        if (!ClassCatalog.IsCreatable(className))
            throw new InvalidOperationException($"Cannot create unsupported or non-creatable class '{className}'.");
        return CreateRuntime(className);
    }

    internal static Instance CreateRuntime(string className)
    {
        if (GuiDefaults.IsCreatable(className)) return new GuiInstance(className);
        return className switch
        {
            "Script" or "LocalScript" => new ScriptInstance(className),
            "Part" => new Part(),
            "SpawnLocation" => new SpawnLocation(),
            "Message" => new Message(),
            "ForceField" => new ForceField(),
            "Model" => new Model(),
            "Camera" => new Camera(),
            "Weld" or "Snap" or "Glue" or "ManualWeld" or "WeldConstraint"
                or "Rotate" or "RotateP" or "RotateV" => new RigidJoint(className),
            "Tool" => new Tool(),
            "Team" => new Team(),
            "Player" => new Player(),
            "Players" => new Players(),
            "RunService" => new RunService(),
            "GuiService" => new GuiService(),
            "MarketplaceService" => new MarketplaceService(),
            "Lighting" => new Lighting(),
            "UserInputService" => new UserInputService(),
            "ContextActionService" => new ContextActionService(),
            "RemoteEvent" => new RemoteEvent(),
            "RemoteFunction" => new RemoteFunction(),
            "IntValue" or "NumberValue" or "BoolValue" or "StringValue" or "ObjectValue" or "Vector3Value" or "CFrameValue" or "Color3Value" or "BrickColorValue" => new ValueObject(className),
            "BindableEvent" => new BindableEvent(),
            "Humanoid" => new Humanoid(),
            "Sky" => new Sky(),
            "Sound" => new Sound(),
            "Trail" => new Trail(),
            "Beam" => new Beam(),
            "Attachment" => new Attachment(),
            "Fire" => new Fire(),
            "ParticleEmitter" => new ParticleEmitter(),
            "Explosion" => new Explosion(),
            "BodyVelocity" => new BodyVelocity(),
            _ => new Instance(className),
        };
    }

    /// <summary>Tests this instance against the supported class hierarchy.</summary>
    /// <param name="className">Requested class or ancestor.</param>
    /// <returns>True for an exact or inherited match.</returns>
    public bool IsA(string className) => ClassCatalog.IsA(ClassName, className);
    /// <summary>Returns a snapshot of direct children in insertion order.</summary>
    /// <returns>An independent array of child references.</returns>
    public IReadOnlyList<Instance> GetChildren() => children.ToArray();
    internal ReadOnlySpan<Instance> ChildSpan => System.Runtime.InteropServices.CollectionsMarshal.AsSpan(children);

    /// <summary>Enumerates descendants depth first, visiting each parent before its children.</summary>
    /// <returns>A deferred traversal excluding this node.</returns>
    public IEnumerable<Instance> GetDescendants() => GetDescendants(null);

    internal IEnumerable<Instance> GetDescendants(Func<Instance, bool>? shouldPrune)
    {
        var pending = new Stack<Instance>();
        for (var index = children.Count - 1; index >= 0; index--) pending.Push(children[index]);
        while (pending.TryPop(out var child))
        {
            if (shouldPrune?.Invoke(child) == true) continue;
            yield return child;
            for (var index = child.children.Count - 1; index >= 0; index--) pending.Push(child.children[index]);
        }
    }

    /// <summary>Walks up from the immediate parent to the root, excluding this instance.</summary>
    /// <returns>Ancestor references in nearest-first order.</returns>
    public IEnumerable<Instance> GetAncestors()
    {
        for (var ancestor = Parent; ancestor is not null; ancestor = ancestor.Parent) yield return ancestor;
    }

    /// <summary>Tests strict ancestry, excluding the node itself.</summary>
    /// <param name="ancestor">Candidate parent or higher ancestor.</param>
    /// <returns>True if the candidate occurs in the parent chain.</returns>
    public bool IsDescendantOf(Instance ancestor)
    {
        for (var current = parent; current is not null; current = current.parent)
            if (current == ancestor) return true;
        return false;
    }

    /// <summary>Returns the first matching child or descendant, or null when absent.</summary>
    /// <param name="name">Exact child name.</param>
    /// <param name="isRecursive">Whether to search below direct children.</param>
    /// <returns>The first match in traversal order, or null.</returns>
    public Instance? FindFirstChild(string name, bool isRecursive = false) =>
        (isRecursive ? GetDescendants() : GetChildren()).FirstOrDefault(child => child.Name == name);

    /// <summary>Builds the dot-separated name path without the DataModel ancestor.</summary>
    /// <returns>A diagnostic path that may be shared by same-named siblings.</returns>
    public string GetFullName()
    {
        var names = GetAncestors().Reverse().Where(ancestor => ancestor.ClassName != "DataModel")
            .Select(ancestor => ancestor.Name).Append(Name);
        return string.Join('.', names);
    }

    /// <summary>Signals destruction across the subtree before detaching nodes and closing their signals.</summary>
    /// <exception cref="InvalidOperationException">A node is already changing parent or cannot be detached.</exception>
    public void Destroy()
    {
        if (IsDestroyed || isDestroying) return;
        ValidateParent(null);
        var subtree = GetDescendants().Prepend(this).ToArray();
        foreach (var instance in subtree)
        {
            if (instance.isChangingParent)
                throw new InvalidOperationException("Cannot destroy an Instance while its Parent is changing.");
        }
        foreach (var instance in subtree) instance.isDestroying = true;
        foreach (var instance in subtree) instance.FireSignal("Destroying");
        foreach (var instance in subtree)
        {
            instance.SetParent(null, true);
            instance.IsDestroyed = true;
            instance.CloseSignals();
        }
    }

    /// <summary>Destroys each child from a snapshot, leaving this instance alive.</summary>
    public void ClearAllChildren()
    {
        foreach (var child in children.ToArray()) child.Destroy();
    }

    /// <summary>Copies archivable descendants and remaps internal references. Returns null for a nonarchivable root.</summary>
    /// <returns>A detached copy, or null when Archivable is false.</returns>
    public Instance? Clone()
    {
        if (!Archivable) return null;
        var clones = new Dictionary<Instance, Instance>();
        var result = CloneTree(clones);
        foreach (var (original, clone) in clones) original.ResolveCloneReferences(clone, clones);
        return result;
    }

    private Instance CloneTree(Dictionary<Instance, Instance> clones)
    {
        var clone = ClassName is "PlayerScripts" or "PlayerGui" or "StarterPlayerScripts"
            ? CreateRuntime(ClassName) : Create(ClassName);
        clones.Add(this, clone);
        clone.Name = Name;
        clone.ScriptSource = ScriptSource;
        CopyMetadataTo(clone);
        CopyPropertiesTo(clone);
        foreach (var child in children)
        {
            if (child.Archivable) child.CloneTree(clones).Parent = clone;
        }
        return clone;
    }

    /// <summary>Checks for a hierarchy or change signal common to all instances.</summary>
    /// <param name="name">Event name to test.</param>
    /// <returns>True for a base instance event.</returns>
    public static bool IsSignalName(string name) => name is "Changed" or "ChildAdded" or "ChildRemoved"
        or "AncestryChanged" or "Destroying" or "DescendantAdded" or "DescendantRemoving";

    /// <summary>Returns the shared signal for a supported event on this instance.</summary>
    /// <param name="name">Supported event name.</param>
    /// <returns>The cached signal for that name.</returns>
    /// <exception cref="InvalidOperationException">This event is unsupported.</exception>
    public ScriptSignal GetSignal(string name)
    {
        if (!IsSignalName(name) && !(this is UserInputService input && input.HasInputSignal(name))) throw new InvalidOperationException($"Unsupported signal '{name}'.");
        return GetOrCreateSignal(signals, name);
    }

    /// <summary>Returns the signal scoped to changes of one supported property.</summary>
    /// <param name="property">Property name validated against this instance.</param>
    /// <returns>The cached property-specific signal.</returns>
    /// <exception cref="InvalidOperationException">The instance lacks the named property.</exception>
    public ScriptSignal GetPropertyChangedSignal(string property)
    {
        if (!HasProperty(property)) throw new InvalidOperationException($"Unknown property '{property}'.");
        return GetOrCreateSignal(propertySignals, property);
    }

    /// <summary>Tests whether a property supports change subscriptions.</summary>
    /// <param name="property">Property name to validate.</param>
    /// <returns>True if supported.</returns>
    protected virtual bool HasProperty(string property) =>
        property is "Name" or "Parent" or "Archivable" or "ClassName" or "className"
        || ClassName == "GamepadService" && property == "GamepadCursorEnabled"
        || ClassName == "DataModel" && property == "Workspace";

    /// <summary>Copies per-class state into a new node before cloning its children.</summary>
    /// <param name="clone">New instance receiving the copied values.</param>
    protected virtual void CopyPropertiesTo(Instance clone) { }

    /// <summary>Remaps references after the complete archivable subtree has been copied.</summary>
    /// <param name="clone">New instance receiving references.</param>
    /// <param name="clones">Map of original nodes to their copies.</param>
    protected virtual void ResolveCloneReferences(Instance clone, IReadOnlyDictionary<Instance, Instance> clones) { }

    private ScriptSignal GetOrCreateSignal(Dictionary<string, ScriptSignal> source, string key)
    {
        if (source.TryGetValue(key, out var signal)) return signal;
        signal = new ScriptSignal();
        if (IsDestroyed) signal.Close();
        source.Add(key, signal);
        return signal;
    }

    internal void NotifyMutation(string property) => NotifyDescendantMutation(this, property);

    private void NotifyDescendantMutation(Instance origin, string property)
    {
        for (Instance? ancestor = this; ancestor is not null; ancestor = ancestor.Parent)
            ancestor.DescendantMutated?.Invoke(origin, property);
    }

    /// <summary>Publishes property change notifications to script observers.</summary>
    /// <param name="property">Name of the property that changed.</param>
    protected virtual void FirePropertyChanged(string property)
    {
        NotifyMutation(property);
        FireSignal("Changed", property);
        if (propertySignals.TryGetValue(property, out var signal)) signal.Fire();
    }

    private void FireSignal(string signalName, params object?[] arguments)
    {
        if (signals.TryGetValue(signalName, out var signal)) signal.Fire(arguments);
    }

    private void CloseSignals()
    {
        CloseMetadataSignals();
        foreach (var signal in signals.Values) signal.Close();
        foreach (var signal in propertySignals.Values) signal.Close();
    }

    private void ValidateParent(Instance? value, bool canDestroy = false)
    {
        if (ClassName == "DataModel" || IsDestroyed || isDestroying && !canDestroy || isChangingParent)
            throw new InvalidOperationException("Parent is locked.");
        if (ClassCatalog.IsService(ClassName) && parent is not null && value != parent)
            throw new InvalidOperationException("Service Parent is locked to its DataModel.");
        if (value?.IsDestroyed == true || value?.isDestroying == true)
            throw new InvalidOperationException("Cannot parent to a destroyed Instance.");
        if (value == this || value?.IsDescendantOf(this) == true)
            throw new InvalidOperationException("Parent would create a hierarchy cycle.");
    }

    private void SetParent(Instance? value, bool canDestroy = false)
    {
        ValidateParent(value, canDestroy);
        if (parent == value) return;
        var previous = parent;
        var subtree = GetDescendants().Prepend(this).ToArray();
        if (subtree.Any(instance => instance.isChangingParent))
            throw new InvalidOperationException("Cannot change an overlapping hierarchy during removal.");
        var previousAncestors = GetAncestors().ToArray();
        var nextAncestors = value is null ? [] : value.GetAncestors().Prepend(value).ToArray();
        foreach (var instance in subtree) instance.isChangingParent = true;
        try
        {
            FireDescendantChanges(previousAncestors.Except(nextAncestors), subtree, "DescendantRemoving");
        }
        finally
        {
            foreach (var instance in subtree) instance.isChangingParent = false;
        }
        ValidateParent(value, canDestroy);
        previous?.children.Remove(this);
        parent = value;
        parent?.children.Add(this);
        previous?.NotifyDescendantMutation(this, "Parent");
        previous?.NotifyMutation("Descendants");
        NotifyMutation("Parent");
        var version = ++parentVersion;
        previous?.FireSignal("ChildRemoved", this);
        if (parentVersion != version) return;
        FirePropertyChanged("Parent");
        if (parentVersion != version) return;
        foreach (var instance in subtree)
        {
            if (instance == this || instance.IsDescendantOf(this))
                instance.FireSignal("AncestryChanged", this, value);
            if (parentVersion != version) return;
        }
        value?.FireSignal("ChildAdded", this);
        if (parentVersion != version) return;
        FireDescendantChanges(nextAncestors.Except(previousAncestors), subtree, "DescendantAdded");
    }

    private static void FireDescendantChanges(IEnumerable<Instance> ancestors, Instance[] subtree, string signalName)
    {
        foreach (var ancestor in ancestors)
        {
            foreach (var instance in subtree)
            {
                if (signalName == "DescendantAdded" && !instance.IsDescendantOf(ancestor)) continue;
                ancestor.FireSignal(signalName, instance);
            }
        }
    }
}
