using Woorf.Engine.Datatypes;
using Woorf.Engine.Events;

namespace Woorf.Engine.DataModel;

/// <summary>Tracks held controls, context action consumption and input transitions.</summary>
public sealed class UserInputService : Instance
{
    private static readonly string[] DigitKeys = ["Zero", "One", "Two", "Three", "Four", "Five", "Six", "Seven", "Eight", "Nine"];
    private readonly HashSet<(string Type, string Key)> keys = [];
    private readonly HashSet<(string Type, string Key)> consumed = [];
    /// <summary>Reports a press with its input object and processed flag.</summary>
    public ScriptSignal InputBegan { get; } = new();
    /// <summary>Reports a release including consumption inherited from the press.</summary>
    public ScriptSignal InputEnded { get; } = new();
    /// <summary>Device type of the most recent new press.</summary>
    public GuiEnum LastInputType { get; private set; } = GuiEnum.From("UserInputType", "Keyboard");
    /// <summary>Whether a primary gamepad input has been observed.</summary>
    public bool GamepadEnabled { get; private set; }
    internal bool HasInputSignal(string name) => name is "TouchStarted" or "TouchMoved" or "TouchEnded" or
        "GamepadConnected" or "GamepadDisconnected" or "LastInputTypeChanged" or "TextBoxFocused" or "TextBoxFocusReleased";

    /// <inheritdoc/>
    protected override bool HasProperty(string property) => property is "GamepadEnabled" or "TouchEnabled"
        or "KeyboardEnabled" or "MouseEnabled" or "VREnabled" || base.HasProperty(property);
    internal UserInputService() : base("UserInputService") =>
        GetSignal("Destroying").Connect(_ => { InputBegan.Close(); InputEnded.Close(); });

    /// <summary>Tests a keyboard KeyCode against the held-key set.</summary>
    /// <param name="key">Member of the KeyCode enum.</param>
    /// <returns>True while the keyboard control is pressed.</returns>
    /// <exception cref="InvalidOperationException">The enum type is not KeyCode.</exception>
    public bool IsKeyDown(GuiEnum key)
    {
        if (key.EnumType != "KeyCode") throw new InvalidOperationException("Expected Enum.KeyCode.");
        return keys.Contains(("Keyboard", key.Name));
    }

    /// <summary>Checks whether the current keyboard press was consumed.</summary>
    /// <param name="key">Canonical key name.</param>
    /// <returns>True if this press was handled before gameplay.</returns>
    public bool IsKeyConsumed(string key) => consumed.Contains(("Keyboard", key));

    /// <summary>Normalizes digit names and routes a keyboard transition through context actions.</summary>
    /// <param name="key">Key name or a single decimal digit.</param>
    /// <param name="isDown">True for press and false for release.</param>
    /// <param name="isProcessed">Whether a higher layer consumed the input.</param>
    /// <returns>Whether the transition was handled.</returns>
    public bool SetKey(string key, bool isDown, bool isProcessed)
    {
        if (key.Length == 1 && key[0] is >= '0' and <= '9') key = DigitKeys[key[0] - '0'];
        return SetInput("Keyboard", key, isDown, isProcessed);
    }

    /// <summary>Dispatches a device transition once and returns whether it was processed.</summary>
    /// <param name="inputType">UserInputType member name.</param>
    /// <param name="key">KeyCode member name.</param>
    /// <param name="isDown">True for press and false for release.</param>
    /// <param name="isProcessed">Whether to bypass context actions.</param>
    /// <returns>Whether the input was already processed or consumed by an action.</returns>
    public bool SetInput(string inputType, string key, bool isDown, bool isProcessed)
    {
        var identity = (inputType, key);
        if (isDown == keys.Contains(identity)) return consumed.Contains(identity);
        var type = GuiEnum.From("UserInputType", inputType);
        GuiEnum.From("KeyCode", key);
        if (!GamepadEnabled && inputType == "Gamepad1")
        {
            GamepadEnabled = true;
            FirePropertyChanged(nameof(GamepadEnabled));
            GetSignal("GamepadConnected").Fire(type);
        }
        if (isDown && LastInputType != type)
        {
            LastInputType = type;
            GetSignal("LastInputTypeChanged").Fire(type);
        }
        if (isDown) keys.Add(identity);
        else keys.Remove(identity);
        var input = new GuiInputObject(default, default, inputType, isDown ? "Begin" : "End", key);
        if (!isProcessed && Parent is DataModel game &&
            game.FindService("ContextActionService") is ContextActionService actions)
            isProcessed = actions.Dispatch(input);
        if (isDown && isProcessed) consumed.Add(identity);
        else if (!isDown) isProcessed |= consumed.Remove(identity);
        (isDown ? InputBegan : InputEnded).Fire(input, isProcessed);
        return isProcessed;
    }

    /// <summary>Synthesizes releases for every held device control on focus loss.</summary>
    public void ReleaseKeys()
    {
        foreach (var (type, key) in keys.ToArray()) SetInput(type, key, false, false);
    }
}
