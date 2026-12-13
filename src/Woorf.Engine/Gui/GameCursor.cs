using Woorf.Engine.Datatypes;

namespace Woorf.Engine.Gui;

/// <summary>Virtual pointer shared by desktop and browser input adapters.</summary>
public sealed class GameCursor
{
    private GuiRect viewport;
    /// <summary>Current viewport-relative cursor position in pixels.</summary>
    public Vector2 Position { get; private set; }

    /// <summary>Centers the first valid viewport and clamps the existing cursor on later resizes.</summary>
    /// <param name="width">Viewport width in pixels.</param>
    /// <param name="height">Viewport height in pixels.</param>
    public void Resize(int width, int height)
    {
        if (viewport.Width == width && viewport.Height == height) return;
        var shouldCenter = viewport.Width <= 0 || viewport.Height <= 0;
        viewport = new GuiRect(0, 0, width, height);
        if (shouldCenter) Position = new Vector2(width / 2f, height / 2f);
        Move(0, 0, false);
    }

    /// <summary>Applies relative motion unless camera capture has frozen the cursor.</summary>
    /// <param name="deltaX">Horizontal pixel delta.</param>
    /// <param name="deltaY">Vertical pixel delta.</param>
    /// <param name="isFrozen">Whether camera motion owns the pointer.</param>
    public void Move(float deltaX, float deltaY, bool isFrozen)
    {
        if (isFrozen) return;
        Place(Position.X + deltaX, Position.Y + deltaY);
    }

    /// <summary>Clamps an absolute position to the drawable pixel range.</summary>
    /// <param name="x">Horizontal pixel coordinate.</param>
    /// <param name="y">Vertical pixel coordinate.</param>
    public void Place(float x, float y) => Position = new Vector2(
        Math.Clamp(x, 0, Math.Max(0, viewport.Width - 1)),
        Math.Clamp(y, 0, Math.Max(0, viewport.Height - 1)));

    /// <summary>Yields shadow and tip commands only for a visible cursor in a nonempty viewport.</summary>
    /// <param name="isVisible">Whether the game cursor should be displayed.</param>
    /// <returns>Deferred cursor paint operations.</returns>
    public IEnumerable<GuiDrawCommand> Draw(bool isVisible)
    {
        if (!isVisible || viewport.Width <= 0 || viewport.Height <= 0) yield break;
        var shadow = new GuiRect(Position.X - 1, Position.Y - 1, 10, 10);
        var tip = new GuiRect(Position.X, Position.Y, 6, 6);
        yield return new("Rectangle", shadow, viewport, new Color3(0, 0, 0), 1, Radius: 3);
        yield return new("Rectangle", tip, viewport, new Color3(1, 1, 1), 1, Radius: 2);
    }
}
