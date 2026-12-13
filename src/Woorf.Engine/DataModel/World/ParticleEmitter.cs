using Woorf.Engine.Datatypes;

namespace Woorf.Engine.DataModel;

/// <summary>Stores emission settings and appearance sequences for scripted particles.</summary>
public sealed class ParticleEmitter : Instance
{
    private SequenceValue color = SequenceValue.White;
    private SequenceValue transparency = SequenceValue.Opaque;
    private SequenceValue size = SequenceValue.Opaque;
    private double rate = 20;
    private NumberRange speed = new(5, 5);
    private bool isEnabled = true;

    internal ParticleEmitter() : base("ParticleEmitter") { }

    /// <summary>Whether continuous emission is requested.</summary>
    public bool Enabled { get => isEnabled; set { if (isEnabled == value) return; isEnabled = value; FirePropertyChanged(nameof(Enabled)); } }
    /// <summary>Color over normalized particle lifetime.</summary>
    public SequenceValue Color { get => color; set { if (color == value) return; color = value; FirePropertyChanged(nameof(Color)); } }
    /// <summary>Transparency over normalized particle lifetime.</summary>
    public SequenceValue Transparency { get => transparency; set { if (transparency == value) return; transparency = value; FirePropertyChanged(nameof(Transparency)); } }
    /// <summary>Size over normalized particle lifetime.</summary>
    public SequenceValue Size { get => size; set { if (size == value) return; size = value; FirePropertyChanged(nameof(Size)); } }

    /// <summary>Requested particles per second.</summary>
    public double Rate
    {
        get => rate;
        set => SetNumber(ref rate, value, 0, 100000, nameof(Rate));
    }

    /// <summary>Range of initial particle speeds.</summary>
    public NumberRange Speed
    {
        get => speed;
        set
        {
            if (speed == value) return;
            speed = value;
            FirePropertyChanged(nameof(Speed));
        }
    }

    /// <inheritdoc/>
    protected override bool HasProperty(string property) => property is nameof(Enabled) or nameof(Color)
        or nameof(Transparency) or nameof(Size) or nameof(Rate) or nameof(Speed) || base.HasProperty(property);

    /// <inheritdoc/>
    protected override void CopyPropertiesTo(Instance clone)
    {
        var emitter = (ParticleEmitter)clone;
        emitter.color = color;
        emitter.transparency = transparency;
        emitter.size = size;
        emitter.rate = rate;
        emitter.speed = speed;
        emitter.isEnabled = isEnabled;
    }

    private void SetNumber(ref double field, double value, double minimum, double maximum, string property)
    {
        if (!double.IsFinite(value)) throw new ArgumentException("Expected finite particle value.");
        var next = Math.Clamp(value, minimum, maximum);
        if (field == next) return;
        field = next;
        FirePropertyChanged(property);
    }
}
