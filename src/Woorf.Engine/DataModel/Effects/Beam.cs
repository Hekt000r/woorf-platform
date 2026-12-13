using Woorf.Engine.Datatypes;

namespace Woorf.Engine.DataModel;

/// <summary>Stores a beam's endpoints and appearance for script and clone operations.</summary>
public sealed class Beam : Instance
{
    private static readonly Dictionary<string, object?> Defaults = new()
    {
        ["Attachment0"] = null, ["Attachment1"] = null,
        ["Enabled"] = true, ["FaceCamera"] = false, ["Color"] = SequenceValue.White,
        ["Transparency"] = SequenceValue.Opaque, ["Texture"] = "",
        ["Width0"] = 1d, ["Width1"] = 1d, ["Segments"] = 10d,
        ["TextureSpeed"] = 1d, ["LightEmission"] = 0d, ["CurveSize0"] = 0d, ["CurveSize1"] = 0d,
    };
    private readonly Dictionary<string, object?> values = [];

    internal Beam() : base("Beam") { }
    internal bool HasBeamProperty(string property) => Defaults.ContainsKey(property);
    internal object? GetBeamProperty(string property) =>
        values.TryGetValue(property, out var value) ? value : Defaults[property];

    internal void SetBeamProperty(string property, object? value)
    {
        if (Equals(GetBeamProperty(property), value)) return;
        values[property] = value;
        FirePropertyChanged(property);
    }

    /// <inheritdoc/>
    protected override bool HasProperty(string property) => HasBeamProperty(property) || base.HasProperty(property);

    /// <inheritdoc/>
    protected override void CopyPropertiesTo(Instance clone)
    {
        foreach (var (property, value) in values)
            if (value is not Attachment) ((Beam)clone).values[property] = value;
    }

    /// <inheritdoc/>
    protected override void ResolveCloneReferences(Instance clone, IReadOnlyDictionary<Instance, Instance> clones)
    {
        foreach (var (property, value) in values)
            if (value is Attachment attachment) ((Beam)clone).values[property] = clones.GetValueOrDefault(attachment, attachment);
    }
}
