using Woorf.Engine.DataModel;
using Woorf.Engine.Datatypes;

namespace Woorf.Engine.Gui;

/// <summary>Pixel rectangle with a top-left origin.</summary>
/// <param name="X">Horizontal component.</param>
/// <param name="Y">Vertical component.</param>
/// <param name="Width">Width in pixels.</param>
/// <param name="Height">Height in pixels.</param>
public readonly record struct GuiRect(float X, float Y, float Width, float Height)
{
    /// <summary>Includes the top and left boundaries and excludes the bottom and right boundaries.</summary>
    /// <param name="x">Horizontal pixel coordinate.</param>
    /// <param name="y">Vertical pixel coordinate.</param>
    /// <returns>True inside the half-open rectangle.</returns>
    public bool Contains(float x, float y) => Width > 0 && Height > 0 && x >= X && y >= Y && x < X + Width && y < Y + Height;
    /// <summary>Clips to the common area, clamping disjoint extents to zero.</summary>
    /// <param name="other">Clipping rectangle.</param>
    /// <returns>Intersection with nonnegative dimensions.</returns>
    public GuiRect Intersect(GuiRect other)
    {
        var x = Math.Max(X, other.X); var y = Math.Max(Y, other.Y);
        return new(x, y, Math.Max(0, Math.Min(X + Width, other.X + other.Width) - x),
            Math.Max(0, Math.Min(Y + Height, other.Y + other.Height) - y));
    }
}

/// <summary>Platform-neutral paint operation with clipping, typography and texture settings.</summary>
/// <param name="Kind">Drawing primitive identifier.</param>
/// <param name="Bounds">Destination rectangle in pixels.</param>
/// <param name="Clip">Visible region after clipping.</param>
/// <param name="Color">Tint or sample color.</param>
/// <param name="Opacity">Alpha from transparent zero to opaque one.</param>
/// <param name="Content">Display text or texture identifier.</param>
/// <param name="TextSize">Font size in pixels.</param>
/// <param name="XAlignment">Horizontal text alignment.</param>
/// <param name="YAlignment">Vertical text alignment.</param>
/// <param name="Wrapped">Whether to wrap lines.</param>
/// <param name="Radius">Corner radius in pixels.</param>
/// <param name="Rotation">Rotation in degrees.</param>
/// <param name="Font">Font family for text rendering.</param>
/// <param name="Bold">Request bold glyphs.</param>
/// <param name="Italic">Request italic glyphs.</param>
/// <param name="Underline">Draw a line below the text.</param>
/// <param name="Strikethrough">Draw a line through the text.</param>
/// <param name="ImageOffset">Origin of the source crop in pixels.</param>
/// <param name="ImageSize">Extent of the source crop in pixels.</param>
/// <param name="ScaleType">Image fitting policy.</param>
/// <param name="TileSize">Dimensions of each repeated tile.</param>
/// <param name="Gradient">Optional color and opacity ramp.</param>
/// <param name="GradientBounds">Reference rectangle for gradient placement.</param>
/// <param name="SliceCenter">Stretchable inner source rectangle.</param>
/// <param name="SliceScale">Scale applied to nine-slice borders.</param>
public sealed record GuiDrawCommand(string Kind, GuiRect Bounds, GuiRect Clip, Color3 Color, float Opacity,
    string Content = "", float TextSize = 14, string XAlignment = "Center", string YAlignment = "Center",
    bool Wrapped = false, float Radius = 0, float Rotation = 0, string Font = "Arial",
    bool Bold = false, bool Italic = false, bool Underline = false, bool Strikethrough = false,
    Vector2 ImageOffset = default, Vector2 ImageSize = default, string ScaleType = "Stretch", Vector2 TileSize = default,
    GuiGradient? Gradient = null, GuiRect GradientBounds = default, GuiRect SliceCenter = default, float SliceScale = 1);

internal sealed record GuiHitTarget(GuiInstance Instance, GuiRect Bounds, GuiRect Clip);
