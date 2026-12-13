namespace Woorf.Engine.DataModel;

/// <summary>Script node whose execution eligibility is tracked by the session lifecycle.</summary>
public sealed class ScriptInstance : Instance
{
    internal ScriptInstance(string className) : base(className) { }
    private bool isEnabled = true;
    private int runContext;
    /// <summary>Whether the lifecycle may start or continue this script.</summary>
    public bool Enabled
    {
        get => isEnabled;
        set
        {
            if (isEnabled == value) return;
            isEnabled = value;
            FirePropertyChanged("Enabled");
            FirePropertyChanged("Disabled");
        }
    }
    /// <summary>Execution context used for client and server selection.</summary>
    public int RunContext
    {
        get => runContext;
        set
        {
            if (value is < 0 or > 2) throw new InvalidOperationException("Unsupported RunContext.");
            if (runContext == value) return;
            runContext = value;
            FirePropertyChanged("RunContext");
        }
    }
    /// <inheritdoc/>
    protected override bool HasProperty(string property) => property is "Enabled" or "Disabled" or "RunContext" || base.HasProperty(property);
    /// <inheritdoc/>
    protected override void CopyPropertiesTo(Instance clone)
    {
        var script = (ScriptInstance)clone;
        script.Enabled = Enabled;
        script.RunContext = RunContext;
    }
}
