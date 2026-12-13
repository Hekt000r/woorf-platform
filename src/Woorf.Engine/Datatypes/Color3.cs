namespace Woorf.Engine.Datatypes;

/// <summary>Single-precision red, green and blue channels, conventionally in the unit interval.</summary>
/// <param name="R">Red channel.</param>
/// <param name="G">Green channel.</param>
/// <param name="B">Blue channel.</param>
public readonly record struct Color3(float R, float G, float B);
