namespace Woorf.Engine.DataModel;

/// <summary>Root of one runtime graph, with endpoint-local services and output.</summary>
public sealed class DataModel : Instance
{
    /// <summary>Creates a game root with its Workspace already attached.</summary>
    public DataModel() : base("DataModel")
    {
        Name = "Game";
        Workspace = GetService("Workspace");
    }

    internal string DataDirectory { get; set; } = Path.Combine(Environment.CurrentDirectory, ".woorf", "data");

    /// <summary>Built-in menu and diagnostic overlay state for this graph.</summary>
    public Gui.CoreGuiOverlay CoreOverlay { get; } = new();
    /// <summary>Recent console output capped at 120 lines of up to 1024 characters.</summary>
    public IReadOnlyCollection<string> ScriptOutput => scriptOutput;
    private readonly Queue<string> scriptOutput = new();

    internal void RecordScriptOutput(string text)
    {
        foreach (var line in text.TrimEnd().Split('\n'))
        {
            if (scriptOutput.Count == 120) scriptOutput.Dequeue();
            scriptOutput.Enqueue(line.Length > 1024 ? line[..1024] : line);
        }
    }

    /// <summary>The world service created with this graph.</summary>
    public Instance Workspace { get; }

    /// <summary>Looks up an existing service without instantiating it.</summary>
    /// <param name="className">Service class name.</param>
    /// <returns>The existing child service, or null.</returns>
    public Instance? FindService(string className) =>
        GetChildren().FirstOrDefault(child => child.ClassName == className && ClassCatalog.IsService(className));

    /// <summary>Returns the service singleton, creating and parenting it on first access.</summary>
    /// <param name="className">Service class name.</param>
    /// <returns>The service attached to this game.</returns>
    /// <exception cref="InvalidOperationException">The class is not a supported service.</exception>
    public Instance GetService(string className)
    {
        if (!ClassCatalog.IsService(className))
            throw new InvalidOperationException($"Unsupported service '{className}'.");
        var service = FindService(className);
        if (service is not null) return service;
        Instance created = className == "Workspace" ? new Workspace() : Instance.CreateRuntime(className);
        if (className == "TextChatService")
            Instance.CreateRuntime("ChatInputBarConfiguration").Parent = created;
        created.Parent = this;
        return created;
    }
}
