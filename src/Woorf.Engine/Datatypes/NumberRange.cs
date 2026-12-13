namespace Woorf.Engine.Datatypes;

/// <summary>Ordered pair of finite bounds for a numeric interval.</summary>
public readonly record struct NumberRange
{
    /// <summary>Creates an interval, rejecting nonfinite or reversed endpoints.</summary>
    /// <param name="min">Inclusive lower endpoint.</param>
    /// <param name="max">Inclusive upper endpoint.</param>
    /// <exception cref="ArgumentException">Bounds are reversed or nonfinite.</exception>
    public NumberRange(float min, float max)
    {
        if (!float.IsFinite(min) || !float.IsFinite(max) || min > max)
            throw new ArgumentException("Expected finite, ordered NumberRange endpoints.");
        Min = min;
        Max = max;
    }

    /// <summary>Inclusive lower bound.</summary>
    public float Min { get; }
    /// <summary>Inclusive upper bound.</summary>
    public float Max { get; }
}
