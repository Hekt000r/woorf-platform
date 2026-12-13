namespace Woorf.Engine.DataModel;

/// <summary>Legacy text announcement stored in the instance hierarchy.</summary>
public sealed class Message : Instance
{
    private string text = "";

    internal Message() : base("Message") { }

    /// <summary>Message content exposed to scripts.</summary>
    public string Text
    {
        get => text;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (text == value) return;
            text = value;
            FirePropertyChanged(nameof(Text));
        }
    }

    /// <inheritdoc/>
    protected override bool HasProperty(string property) => property == nameof(Text) || base.HasProperty(property);
    /// <inheritdoc/>
    protected override void CopyPropertiesTo(Instance clone) => ((Message)clone).text = text;
}
