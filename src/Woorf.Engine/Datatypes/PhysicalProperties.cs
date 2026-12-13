namespace Woorf.Engine.Datatypes;

/// <summary>Density and weighted coefficients used to resolve body contacts.</summary>
public readonly record struct PhysicalProperties
{
    /// <summary>Mass per unit volume.</summary>
    public float Density { get; }
    /// <summary>Resistance to tangential motion at contact.</summary>
    public float Friction { get; }
    /// <summary>Restitution coefficient for collisions.</summary>
    public float Elasticity { get; }
    /// <summary>Contribution of this surface to combined friction.</summary>
    public float FrictionWeight { get; }
    /// <summary>Contribution of this surface to combined restitution.</summary>
    public float ElasticityWeight { get; }
    /// <summary>Fallback properties for parts without a custom override.</summary>
    public static PhysicalProperties Default { get; } = new(0.7f, 0.3f, 0.5f);
    /// <summary>Creates the material coefficients and their mixing weights.</summary>
    /// <param name="density">Mass per unit volume.</param>
    /// <param name="friction">Sliding resistance.</param>
    /// <param name="elasticity">Restitution coefficient.</param>
    /// <param name="frictionWeight">Relative friction influence.</param>
    /// <param name="elasticityWeight">Relative restitution influence.</param>
    /// <exception cref="ArgumentException">A coefficient or weight is nonfinite.</exception>
    public PhysicalProperties(float density, float friction, float elasticity, float frictionWeight = 1, float elasticityWeight = 1)
    {
        Density = Clamp(density, 0.0001f, 100);
        Friction = Clamp(friction, 0, 2);
        Elasticity = Clamp(elasticity, 0, 1);
        FrictionWeight = Clamp(frictionWeight, 0, 100);
        ElasticityWeight = Clamp(elasticityWeight, 0, 100);
    }
    private static float Clamp(float value, float minimum, float maximum) => float.IsFinite(value)
        ? Math.Clamp(value, minimum, maximum) : throw new ArgumentException("Expected finite physical property.");
    internal float[] GetComponents() => [Density, Friction, Elasticity, FrictionWeight, ElasticityWeight];
    internal static PhysicalProperties FromComponents(float[] values) => values.Length == 5
        ? new(values[0], values[1], values[2], values[3], values[4]) : throw new ArgumentException("Expected five physical properties.");
}
