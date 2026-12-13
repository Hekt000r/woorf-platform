namespace Woorf.Engine.DataModel;

public sealed partial class Player
{
    private Mouse? mouse;

    /// <summary>Returns the player's persistent pointer object for tool and input scripts.</summary>
    /// <returns>The same pointer object on subsequent calls for this player.</returns>
    public Mouse GetMouse() => mouse ??= new Mouse(this);
}
