using System.Text.RegularExpressions;
using Woorf.Engine.Datatypes;
using Woorf.Engine.Events;

namespace Woorf.Engine.DataModel;

public partial class Instance
{
    private readonly Dictionary<string, object> attributes = [];
    private readonly Dictionary<string, ScriptSignal> attributeSignals = [];
    private readonly HashSet<string> tags = [];
    /// <summary>Fires with the changed attribute name before the per-attribute signal.</summary>
    public ScriptSignal AttributeChanged { get; } = new();

    /// <summary>Returns the stored attribute or null for a missing name.</summary>
    /// <param name="name">Attribute key.</param>
    /// <returns>Stored value, or null if absent.</returns>
    public object? GetAttribute(string name) => attributes.GetValueOrDefault(name);
    /// <summary>Returns a shallow snapshot of the attribute map.</summary>
    /// <returns>An independent dictionary containing current values.</returns>
    public IReadOnlyDictionary<string, object> GetAttributes() => new Dictionary<string, object>(attributes);
    internal IReadOnlyDictionary<string, object> CaptureAttributes() => attributes.Count == 0
        ? System.Collections.Immutable.ImmutableDictionary<string, object>.Empty : GetAttributes();
    /// <summary>Updates an attribute or removes it on null. Equal values produce no events.</summary>
    /// <param name="name">Nonempty key of up to 100 letters, digits or underscores without the reserved RBX prefix.</param>
    /// <param name="value">Supported scalar or engine value, or null to remove.</param>
    /// <exception cref="InvalidOperationException">The key or value is unsupported.</exception>
    public void SetAttribute(string name, object? value)
    {
        if (!Regex.IsMatch(name, "^[A-Za-z0-9_]+$") || name.Length > 100 || name.StartsWith("RBX", StringComparison.Ordinal))
            throw new InvalidOperationException("Invalid attribute name.");
        if (value is not null && value is not (string or bool or double or Vector3 or CFrame or Color3 or BrickColor or Vector2 or UDim or UDim2))
            throw new InvalidOperationException("Unsupported attribute value.");
        if (Equals(GetAttribute(name), value)) return;
        if (value is null) attributes.Remove(name); else attributes[name] = value;
        NotifyMutation("Attributes");
        AttributeChanged.Fire(name);
        if (attributeSignals.TryGetValue(name, out var signal)) signal.Fire();
    }

    /// <summary>Returns the reusable signal for one attribute, even before the first assignment.</summary>
    /// <param name="name">Attribute key to observe.</param>
    /// <returns>A signal that fires without arguments after the value changes.</returns>
    public ScriptSignal GetAttributeChangedSignal(string name)
    {
        if (!attributeSignals.TryGetValue(name, out var signal))
        {
            signal = new ScriptSignal();
            if (IsDestroyed) signal.Close();
            attributeSignals[name] = signal;
        }
        return signal;
    }

    /// <summary>Adds a unique tag and marks the tag set dirty only on change.</summary>
    /// <param name="tag">Case-sensitive tag to add.</param>
    public void AddTag(string tag)
    {
        ArgumentNullException.ThrowIfNull(tag);
        if (tags.Add(tag)) NotifyMutation("Tags");
    }

    /// <summary>Removes a tag if present and announces actual membership changes.</summary>
    /// <param name="tag">Case-sensitive tag to remove.</param>
    public void RemoveTag(string tag)
    {
        if (tags.Remove(tag)) NotifyMutation("Tags");
    }

    /// <summary>Tests exact tag membership.</summary>
    /// <param name="tag">Case-sensitive tag to test.</param>
    /// <returns>True if the tag is currently attached.</returns>
    public bool HasTag(string tag) => tags.Contains(tag);
    /// <summary>Returns a snapshot of tags with no ordering guarantee.</summary>
    /// <returns>A new array of distinct names.</returns>
    public string[] GetTags() => tags.ToArray();

    private void CopyMetadataTo(Instance clone)
    {
        foreach (var entry in attributes) clone.attributes.Add(entry.Key, entry.Value);
        clone.tags.UnionWith(tags);
    }

    private void CloseMetadataSignals()
    {
        AttributeChanged.Close();
        foreach (var signal in attributeSignals.Values) signal.Close();
    }
}
