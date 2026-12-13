using Woorf.Engine.Datatypes;
using Woorf.Engine.Events;

namespace Woorf.Engine.DataModel;

/// <summary>Stores validated GUI properties, computed layout values and class-specific signals.</summary>
public sealed partial class GuiInstance : Instance
{
    private readonly Dictionary<string, object> properties;
    private readonly Dictionary<string, ScriptSignal> guiSignals = [];
    private bool isFocused;
    private GuiInstance? selectionImage;
    internal GuiInstance? SelectionImage
    {
        get => selectionImage;
        set
        {
            if (selectionImage == value) return;
            selectionImage = value;
            FirePropertyChanged("SelectionImageObject");
        }
    }
    private static readonly HashSet<string> Computed = ["AbsolutePosition", "AbsoluteSize", "AbsoluteRotation", "AbsoluteContentSize", "AbsoluteCanvasSize", "AbsoluteWindowSize", "TextBounds", "TextFits", "ContentText"];

    internal GuiInstance(string className) : base(className)
    {
        properties = GuiDefaults.Create(className);
        GetSignal("Destroying").Connect(_ => { foreach (var signal in guiSignals.Values) signal.Close(); });
    }

    /// <summary>Tests whether the class defines the property, resolving legacy aliases.</summary>
    /// <param name="property">GUI property name.</param>
    /// <returns>True if present in this class's property set.</returns>
    public bool HasGuiProperty(string property) => properties.ContainsKey(CanonicalProperty(property));
    /// <summary>Reads a supported property after alias resolution.</summary>
    /// <param name="property">GUI property name.</param>
    /// <returns>The current boxed value.</returns>
    /// <exception cref="InvalidOperationException">The property is unknown.</exception>
    public object GetGuiProperty(string property) => properties.TryGetValue(CanonicalProperty(property), out var value)
        ? value : throw new InvalidOperationException($"Unknown {ClassName} property '{property}'.");
    /// <summary>Reads a GUI property as the requested managed type.</summary>
    /// <typeparam name="T">Expected managed property type.</typeparam>
    /// <param name="property">GUI property name.</param>
    /// <returns>The current value cast to the requested type.</returns>
    public T Get<T>(string property) => (T)GetGuiProperty(property);
    /// <summary>Returns a shallow snapshot of GUI properties.</summary>
    /// <returns>An independent dictionary including computed values.</returns>
    public IReadOnlyDictionary<string, object> GetGuiProperties() => new Dictionary<string, object>(properties);

    /// <summary>Validates a writable property and updates dependent font or text values.</summary>
    /// <param name="property">Script-writable GUI property.</param>
    /// <param name="value">Proposed value checked against the property schema.</param>
    /// <exception cref="InvalidOperationException">The property is unknown or computed.</exception>
    public void SetGuiProperty(string property, object value)
    {
        property = CanonicalProperty(property);
        if (Computed.Contains(property)) throw new InvalidOperationException($"{property} is read-only.");
        var previous = GetGuiProperty(property);
        var next = GuiDefaults.Validate(property, previous, value);
        Assign(property, next);
        if (property == "Font" && next is GuiEnum { Name: not "Unknown" } font)
            Assign("FontFace", FontFace.FromEnum(font));
        if (property == "FontFace" && next is FontFace face)
            Assign("Font", face.ToEnum());
        if (property == "Text") Assign("ContentText", next);
    }

    private static string CanonicalProperty(string property) => property == "TextWrap" ? "TextWrapped" : property;

    /// <summary>Publishes a layout result when this class supports the computed property.</summary>
    /// <param name="property">Layout-owned property.</param>
    /// <param name="value">Computed result to publish.</param>
    public void SetComputedProperty(string property, object value)
    {
        if (!Computed.Contains(property)) throw new InvalidOperationException($"{property} is not computed.");
        if (!HasGuiProperty(property)) return;
        Assign(property, GuiDefaults.Validate(property, properties[property], value));
    }

    private void Assign(string property, object next)
    {
        if (Equals(properties[property], next)) return;
        properties[property] = next;
        FirePropertyChanged(property);
    }

    /// <summary>Tests whether this GUI class supports an event.</summary>
    /// <param name="name">Case-sensitive event name.</param>
    /// <returns>True for events implemented by this class.</returns>
    public bool HasGuiSignal(string name) => IsA("GuiObject") && name is "MouseEnter" or "MouseLeave" or "MouseMoved" or "InputBegan" or "InputChanged" or "InputEnded" or "TouchTap" or "SelectionGained" or "SelectionLost" or "DragBegin" or "DragStopped"
        || IsA("GuiButton") && name is "Activated" or "MouseButton1Click" or "MouseButton1Down" or "MouseButton1Up" or "MouseButton2Click" or "MouseButton2Down" or "MouseButton2Up"
        || ClassName == "TextBox" && name is "Focused" or "FocusLost";

    /// <summary>Gets or creates the class-specific signal, closed if the instance was destroyed.</summary>
    /// <param name="name">Supported event name.</param>
    /// <returns>The per-instance event signal.</returns>
    /// <exception cref="InvalidOperationException">The signal is unsupported.</exception>
    public ScriptSignal GetGuiSignal(string name)
    {
        if (!HasGuiSignal(name)) throw new InvalidOperationException($"Unsupported {ClassName} signal '{name}'.");
        if (!guiSignals.TryGetValue(name, out var signal))
        {
            guiSignals[name] = signal = new ScriptSignal();
            if (IsDestroyed) signal.Close();
        }
        return signal;
    }

    /// <summary>Dispatches an existing signal only while the instance is alive.</summary>
    /// <param name="name">GUI event to deliver.</param>
    /// <param name="arguments">Ordered payload passed to listeners.</param>
    public void FireGuiSignal(string name, params object?[] arguments)
    {
        if (!IsDestroyed && guiSignals.TryGetValue(name, out var signal)) signal.Fire(arguments);
    }

    /// <summary>Whether this text box owns editing focus.</summary>
    public bool IsFocused => isFocused;
    /// <summary>Changes text box focus, applying clear-on-focus and reporting submission on blur.</summary>
    /// <param name="value">Whether the text box gains focus.</param>
    /// <param name="submitted">Whether a focus loss committed the edit.</param>
    /// <exception cref="InvalidOperationException">The control is not a text box.</exception>
    public void SetFocused(bool value, bool submitted = false)
    {
        if (ClassName != "TextBox") throw new InvalidOperationException("Expected TextBox.");
        if (IsDestroyed || isFocused == value) return;
        isFocused = value;
        if (value && Get<bool>("ClearTextOnFocus")) SetGuiProperty("Text", "");
        if (value) FireGuiSignal("Focused"); else FireGuiSignal("FocusLost", submitted, null);
    }

    /// <inheritdoc/>
    protected override bool HasProperty(string property) => HasGuiProperty(property)
        || property == "SelectionImageObject" && IsA("GuiObject") || base.HasProperty(property);
    /// <inheritdoc/>
    protected override void CopyPropertiesTo(Instance clone)
    {
        var target = (GuiInstance)clone;
        foreach (var (property, value) in properties)
            if (!Computed.Contains(property)) target.properties[property] = value;
        if (target.HasGuiProperty("ContentText")) target.properties["ContentText"] = target.properties["Text"];
    }
}
