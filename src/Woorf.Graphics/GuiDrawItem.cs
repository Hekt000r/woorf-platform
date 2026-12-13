using System.Numerics;

namespace Woorf.Graphics;

/// <summary>Screen-space region in pixels for desktop GUI rendering.</summary>
/// <param name="X">Horizontal component.</param>
/// <param name="Y">Vertical component.</param>
/// <param name="Width">Width in pixels.</param>
/// <param name="Height">Height in pixels.</param>
public readonly record struct GuiBounds(float X, float Y, float Width, float Height);
/// <summary>Gradient coordinates, reference rectangle and samples for a desktop draw.</summary>
/// <param name="Start">Start point of the gradient.</param>
/// <param name="End">End point of the gradient.</param>
/// <param name="Bounds">Destination rectangle in pixels.</param>
/// <param name="Stops">Ordered samples along the gradient.</param>
public sealed record GuiGradientFill(Vector2 Start, Vector2 End, GuiBounds Bounds, GuiGradientSample[] Stops);
/// <summary>One RGBA sample along the gradient axis.</summary>
/// <param name="Time">Normalized position along the gradient.</param>
/// <param name="Color">Tint or sample color.</param>
public readonly record struct GuiGradientSample(float Time, Vector4 Color);
/// <summary>Desktop paint command translated from the shared GUI scene.</summary>
/// <param name="Kind">Drawing primitive identifier.</param>
/// <param name="Bounds">Destination rectangle in pixels.</param>
/// <param name="Clip">Visible region after clipping.</param>
/// <param name="Color">Tint or sample color.</param>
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
/// <param name="SliceCenter">Stretchable inner source rectangle.</param>
/// <param name="SliceScale">Scale applied to nine-slice borders.</param>
public sealed record GuiDrawItem(string Kind, GuiBounds Bounds, GuiBounds Clip, Vector4 Color,
    string Content = "", float TextSize = 14, string XAlignment = "Center", string YAlignment = "Center",
    bool Wrapped = false, float Radius = 0, float Rotation = 0, string Font = "Arial", bool Bold = false,
    bool Italic = false, bool Underline = false, bool Strikethrough = false,
    Vector2 ImageOffset = default, Vector2 ImageSize = default, string ScaleType = "Stretch", Vector2 TileSize = default,
    GuiGradientFill? Gradient = null, GuiBounds SliceCenter = default, float SliceScale = 1);
