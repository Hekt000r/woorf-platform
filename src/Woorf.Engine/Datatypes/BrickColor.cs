namespace Woorf.Engine.Datatypes;

/// <summary>Named palette color identified by its numeric code.</summary>
public readonly struct BrickColor : IEquatable<BrickColor>
{
    private const int DefaultNumber = 194;
    private static readonly Dictionary<int, int> ByNumber = BrickColorPalette.Entries
        .Select((entry, index) => (entry.Number, index)).ToDictionary(item => item.Number, item => item.index);
    private static readonly Dictionary<string, int> ByName = BrickColorPalette.Entries
        .GroupBy(entry => entry.Name, StringComparer.Ordinal).ToDictionary(group => group.Key, group => group.First().Number, StringComparer.Ordinal);
    private static readonly int[] Palette = BrickColorPalette.Entries.Where(entry => entry.Index >= 0)
        .OrderBy(entry => entry.Index).Select(entry => entry.Number).ToArray();
    private readonly int number;

    /// <summary>Resolves a number, falling back to color 194 for unknown codes.</summary>
    /// <param name="number">Palette code to resolve.</param>
    public BrickColor(int number) => this.number = ByNumber.ContainsKey(number) ? number : DefaultNumber;
    /// <summary>Looks up an exact case-sensitive name with fallback to color 194.</summary>
    /// <param name="name">Case-sensitive display name.</param>
    public BrickColor(string name) : this(ByName.GetValueOrDefault(name, DefaultNumber)) { }

    /// <summary>Stable palette identifier including the default for an uninitialized value.</summary>
    public int Number => number == 0 ? DefaultNumber : number;
    /// <summary>Display name from the palette entry.</summary>
    public string Name => Entry.Name;
    /// <summary>RGB channels converted from bytes to the unit interval.</summary>
    public Color3 Color => new(Entry.R / 255f, Entry.G / 255f, Entry.B / 255f);
    private (int Number, string Name, int Index, byte R, byte G, byte B) Entry => BrickColorPalette.Entries[ByNumber[Number]];

    /// <summary>Selects a color by zero-based palette position from 0 through 127.</summary>
    /// <param name="index">Zero-based palette slot.</param>
    /// <returns>The color at the requested slot.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The slot is outside the palette.</exception>
    public static BrickColor FromPalette(int index) => index >= 0 && index < Palette.Length
        ? new(Palette[index]) : throw new ArgumentOutOfRangeException(nameof(index), "BrickColor palette index must be between 0 and 127.");

    /// <summary>Chooses uniformly from indexed palette entries.</summary>
    /// <returns>A color drawn from the indexed palette.</returns>
    public static BrickColor Random() => FromPalette(System.Random.Shared.Next(Palette.Length));

    /// <summary>Finds the palette entry nearest a finite RGB color.</summary>
    /// <param name="color">RGB target.</param>
    /// <returns>The closest palette entry.</returns>
    /// <exception cref="ArgumentException">A color channel is nonfinite.</exception>
    public static BrickColor Closest(Color3 color)
    {
        if (!float.IsFinite(color.R) || !float.IsFinite(color.G) || !float.IsFinite(color.B))
            throw new ArgumentException("BrickColor requires finite RGB components.");
        var best = float.PositiveInfinity;
        var number = DefaultNumber;
        foreach (var entry in BrickColorPalette.Entries)
        {
            var distance = MathF.Abs(color.R - entry.R / 255f) + MathF.Abs(color.G - entry.G / 255f) + MathF.Abs(color.B - entry.B / 255f);
            if (distance >= best) continue;
            best = distance;
            number = entry.Number;
        }
        return new(number);
    }

    /// <summary>Compares resolved numeric codes.</summary>
    /// <param name="other">Value to compare.</param>
    /// <returns>True for equal values.</returns>
    public bool Equals(BrickColor other) => Number == other.Number;
    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is BrickColor other && Equals(other);
    /// <inheritdoc/>
    public override int GetHashCode() => Number.GetHashCode();
    /// <summary>Tests for the same palette number.</summary>
    /// <param name="left">Left operand.</param>
    /// <param name="right">Right operand.</param>
    /// <returns>True when the comparison holds.</returns>
    public static bool operator ==(BrickColor left, BrickColor right) => left.Equals(right);
    /// <summary>Tests for different palette numbers.</summary>
    /// <param name="left">Left operand.</param>
    /// <param name="right">Right operand.</param>
    /// <returns>True when the comparison holds.</returns>
    public static bool operator !=(BrickColor left, BrickColor right) => !left.Equals(right);
    /// <summary>Returns the display name.</summary>
    public override string ToString() => Name;
}
