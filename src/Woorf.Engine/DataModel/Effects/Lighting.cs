namespace Woorf.Engine.DataModel;

/// <summary>Service containing scene lighting settings and sky children.</summary>
public sealed class Lighting : Instance
{
    private double clockTime = 14;

    internal Lighting() : base("Lighting") { }

    /// <summary>Time of day in hours clamped to the interval from zero through 24.</summary>
    public double ClockTime
    {
        get => clockTime;
        set
        {
            if (!double.IsFinite(value)) throw new ArgumentException("Expected finite clock time.");
            var next = Math.Clamp(value, 0, 24);
            if (clockTime == next) return;
            clockTime = next;
            FirePropertyChanged(nameof(ClockTime));
        }
    }

    /// <inheritdoc/>
    protected override bool HasProperty(string property) => property == nameof(ClockTime) || base.HasProperty(property);
    /// <inheritdoc/>
    protected override void CopyPropertiesTo(Instance clone) => ((Lighting)clone).clockTime = clockTime;
}
