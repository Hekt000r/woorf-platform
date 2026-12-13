using Woorf.Engine.Datatypes;
using Woorf.Engine.Scripting;

namespace Woorf.Engine.DataModel;

/// <summary>Per-player pointer state used by legacy input and equipment APIs.</summary>
public sealed class Mouse : Instance
{
    private readonly Player player;
    private string icon = "";
    private Vector2? pointer;

    internal Mouse(Player player) : base("Mouse") => this.player = player;

    /// <summary>Cursor image identifier requested by the script.</summary>
    public string Icon
    {
        get => icon;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (icon == value) return;
            icon = value;
            FirePropertyChanged(nameof(Icon));
        }
    }

    /// <summary>World-space transform of the current pointer target.</summary>
    public CFrame Hit
    {
        get
        {
            var game = player.GetAncestors().OfType<DataModel>().FirstOrDefault();
            if (game?.Workspace is Workspace { CurrentCamera: { } camera } workspace)
                return TracePointer(workspace, camera);
            if (player.Character?.PrimaryPart is BasePart root)
                return root.CFrame * new CFrame(new Vector3(0, 0, -100));
            return CFrame.Identity;
        }
    }

    internal void SetPointer(float x, float y) =>
        pointer = float.IsFinite(x) && float.IsFinite(y) && x >= 0 && y >= 0 ? new(x, y) : null;

    private CFrame TracePointer(Workspace workspace, Camera camera)
    {
        var frame = camera.CFrame;
        var direction = frame.LookVector;
        if (pointer is { } position)
        {
            var viewport = camera.ViewportSize;
            var scale = MathF.Tan((float)camera.FieldOfView * MathF.PI / 360);
            var horizontal = (2 * position.X - viewport.X) / viewport.Y;
            var vertical = 1 - 2 * position.Y / viewport.Y;
            direction = (direction + frame.RightVector * (horizontal * scale)
                + frame.UpVector * (vertical * scale)).Unit;
        }
        var offset = direction * 10000;
        var hit = HeadlessRaycast.FindHitPosition(workspace, frame.Position, offset, player.Character);
        return CFrame.LookAlong(hit ?? frame.Position + offset, direction, frame.UpVector);
    }

    /// <inheritdoc/>
    protected override bool HasProperty(string property) => property is nameof(Icon) or nameof(Hit) || base.HasProperty(property);
}
