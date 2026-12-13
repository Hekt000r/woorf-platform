namespace Woorf.Engine.Datatypes;

/// <summary>Pointer or key event payload shared by GUI signals and input actions.</summary>
/// <param name="Position">Pointer coordinates at the event.</param>
/// <param name="Delta">Change since the previous sample.</param>
/// <param name="InputType">Device or input category.</param>
/// <param name="InputState">Transition phase.</param>
/// <param name="KeyCode">Logical control name.</param>
public sealed record GuiInputObject(Vector3 Position, Vector3 Delta,
    string InputType = "MouseMovement", string InputState = "Change", string KeyCode = "Unknown");
