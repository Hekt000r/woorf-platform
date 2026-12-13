using System.Numerics;

namespace Woorf.Graphics;

/// <summary>Prepares reusable draw buffers shared by desktop and browser rendering.</summary>
public sealed class SceneDrawState
{
    private readonly List<(RenderItem Item, float Depth)> transparent = [];
    private readonly InstanceBatch singleItem = new();
    /// <summary>Background RGB used when clearing the frame.</summary>
    public static Vector3 ClearColor => new(0.055f, 0.075f, 0.11f);
    /// <summary>Active opaque box batch for the prepared scene.</summary>
    public InstanceBatch Boxes { get; } = new();
    /// <summary>Active opaque sphere batch for the prepared scene.</summary>
    public InstanceBatch Spheres { get; } = new();
    /// <summary>Camera matrix calculated by the last preparation pass.</summary>
    public Matrix4x4 ViewProjection { get; private set; }
    /// <summary>Eye position used to sort translucent geometry.</summary>
    public Vector3 Eye { get; private set; }
    /// <summary>Translucent items sorted by descending depth along the camera direction.</summary>
    public IReadOnlyList<(RenderItem Item, float Depth)> Transparent => transparent;

    /// <summary>Replaces the opaque batches and sorts translucent items from back to front.</summary>
    /// <param name="items">Geometry for this frame. Fully invisible items are skipped.</param>
    /// <param name="camera">Viewpoint used for projection and depth ordering.</param>
    /// <param name="aspect">Viewport width divided by height.</param>
    public void Prepare(IReadOnlyList<RenderItem> items, PerspectiveCamera camera, float aspect)
    {
        ViewProjection = camera.GetViewProjection(aspect); Eye = camera.Position;
        Boxes.Begin(); Spheres.Begin();
        transparent.Clear();
        var forward = Vector3.Normalize(camera.Target - Eye);
        for (var index = 0; index < items.Count; index++)
        {
            var item = items[index];
            if (item.Opacity <= 0) continue;
            if (item.Opacity < 1)
            {
                transparent.Add((item, Vector3.Dot(item.Transform.Translation - Eye, forward)));
                continue;
            }
            (item.Shape == MeshShape.Sphere ? Spheres : Boxes).Append(item);
        }
        transparent.Sort(static (left, right) => right.Depth.CompareTo(left.Depth));
    }

    /// <summary>Encodes one draw into a reusable scratch batch.</summary>
    /// <param name="item">Item to encode.</param>
    /// <returns>A borrowed buffer. Consume its data before the next call to this method.</returns>
    public InstanceBatch EncodeSingleItem(RenderItem item)
    {
        singleItem.Begin();
        singleItem.Append(item);
        return singleItem;
    }
}
