using Woorf.Engine.Datatypes;

namespace Woorf.Engine.DataModel;

/// <summary>Legacy velocity controller that requests bounded force along each axis.</summary>
public sealed class BodyVelocity : Instance
{
    private Vector3 velocity, maxForce;
    private double power = 1250;

    internal BodyVelocity() : base("BodyVelocity") { }

    /// <summary>Target velocity in studs per second.</summary>
    public Vector3 Velocity
    {
        get => velocity;
        set { if (velocity == value) return; velocity = value; FirePropertyChanged(nameof(Velocity)); }
    }

    /// <summary>Per-axis cap on the requested force.</summary>
    public Vector3 MaxForce
    {
        get => maxForce;
        set { if (maxForce == value) return; maxForce = value; FirePropertyChanged(nameof(MaxForce)); }
    }

    /// <summary>Proportional gain applied to velocity error.</summary>
    public double P
    {
        get => power;
        set
        {
            if (!double.IsFinite(value)) throw new ArgumentException("Expected finite power.");
            var next = Math.Max(0, value);
            if (power == next) return;
            power = next;
            FirePropertyChanged(nameof(P));
        }
    }

    /// <inheritdoc/>
    protected override bool HasProperty(string property) => property is nameof(Velocity) or nameof(MaxForce) or nameof(P) || base.HasProperty(property);

    internal Vector3 CalculateForce(Vector3 currentVelocity, float inverseMass, float gravity, float step)
    {
        // A high gain can cross the target in one step. Limit the correction
        // to the remaining velocity error, including the upcoming gravity step.
        var gain = Math.Min(power, 1d / (inverseMass * step));
        var error = velocity - currentVelocity + new Vector3(0, gravity * step, 0);
        return new(LimitForce(error.X * gain, maxForce.X), LimitForce(error.Y * gain, maxForce.Y), LimitForce(error.Z * gain, maxForce.Z));
    }

    private static float LimitForce(double force, float maximum)
    {
        if (!double.IsFinite(force) || float.IsNaN(maximum)) return 0;
        var limit = Math.Min(Math.Max(0, maximum), float.MaxValue);
        return (float)Math.Clamp(force, -limit, limit);
    }

    /// <inheritdoc/>
    protected override void CopyPropertiesTo(Instance clone)
    {
        var body = (BodyVelocity)clone;
        body.velocity = velocity;
        body.maxForce = maxForce;
        body.power = power;
    }
}
