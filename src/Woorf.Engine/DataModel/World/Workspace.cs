namespace Woorf.Engine.DataModel;

/// <summary>Root model for simulated objects and client camera state.</summary>
public sealed class Workspace : Model
{
    private double gravity = 196.2;
    private Camera? currentCamera;
    private Events.ScriptConnection? cameraParentChanged;
    internal Workspace() : base("Workspace") { }
    private double fallenPartsDestroyHeight = -500;
    /// <summary>Enables removal of falling parts below the configured height.</summary>
    public bool FallHeightEnabled { get; set; } = true;
    /// <summary>World Y threshold in studs below which falling parts are detached.</summary>
    public double FallenPartsDestroyHeight
    {
        get => fallenPartsDestroyHeight;
        set => fallenPartsDestroyHeight = double.IsFinite(value) ? Math.Clamp(value, -50000, 50000)
            : throw new ArgumentException("Expected finite fall height.");
    }

    /// <summary>Downward acceleration in studs per second squared.</summary>
    public double Gravity
    {
        get => gravity;
        set
        {
            if (!double.IsFinite(value) || Math.Abs(value) > float.MaxValue) throw new ArgumentException("Expected finite gravity.");
            if (gravity == value) return;
            gravity = value;
            FirePropertyChanged("Gravity");
        }
    }
    /// <summary>Lazily created camera on a client, or null outside a client graph.</summary>
    public Camera? CurrentCamera => Parent is DataModel game && ((RunService)game.GetService("RunService")).IsClient()
        ? currentCamera ?? SetCurrentCamera(null) : null;

    internal Camera SetCurrentCamera(Camera? camera)
    {
        if (camera is null || !camera.IsDescendantOf(this)) camera = new Camera { Parent = this };
        if (currentCamera == camera) return camera;
        var previous = currentCamera;
        cameraParentChanged?.Disconnect();
        currentCamera = camera;
        cameraParentChanged = camera.GetPropertyChangedSignal("Parent").Connect(_ =>
        {
            if (currentCamera == camera && !camera.IsDescendantOf(this)) SetCurrentCamera(null);
        });
        var obsolete = GetChildren().OfType<Camera>().Where(other => other != camera).ToArray();
        foreach (var other in obsolete) other.Destroy();
        if (previous != camera && previous?.IsDescendantOf(this) == true) previous.Destroy();
        FirePropertyChanged(nameof(CurrentCamera));
        return camera;
    }

    /// <inheritdoc/>
    protected override bool HasProperty(string property) =>
        property is nameof(Gravity) or nameof(FallHeightEnabled) or nameof(FallenPartsDestroyHeight) or nameof(CurrentCamera) || base.HasProperty(property);
}
