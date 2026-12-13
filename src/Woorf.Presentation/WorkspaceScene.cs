namespace Woorf.Presentation;

using System.Numerics;
using Woorf.Engine.DataModel;
using Woorf.Graphics;

internal sealed class WorkspaceScene : IDisposable
{
    private readonly Instance workspace;
    private Dictionary<BasePart, int> slots = [], rebuildSlots = [];
    private readonly HashSet<BasePart> dirty = [];
    private readonly HashSet<BasePart> parts = [];
    private RenderItem[] items = [];
    private bool hasScanned;
    private bool isHierarchyDirty = true;
    private BasePart? hiddenPart;
    internal long FullScans { get; private set; }
    internal long CapturedParts { get; private set; }

    internal WorkspaceScene(Instance workspace)
    {
        this.workspace = workspace;
        workspace.DescendantMutated += OnMutation;
    }

    private void OnMutation(Instance instance, string property)
    {
        if (property == "Parent")
        {
            if (instance is Humanoid) isHierarchyDirty = true;
            if (instance is BasePart movedPart) MarkMoved(movedPart);
            foreach (var descendant in instance.GetDescendants().OfType<BasePart>()) MarkMoved(descendant);
        }
        else if (instance is Model && property is "PrimaryPart" or "Attributes"
            || property == "Name" && instance is BasePart { Parent: Model model } && model.GetAttribute("WoorfCharacter") is true)
            isHierarchyDirty = true;
        else if (instance is BasePart part && property is "CFrame" or "Size" or "Anchored" or "Shape" or "Color" or "Attributes" or "Transparency") dirty.Add(part);
    }

    private void MarkMoved(BasePart part)
    {
        if (part.IsDescendantOf(workspace)) parts.Add(part);
        else parts.Remove(part);
        isHierarchyDirty = true;
        dirty.Add(part);
    }

    internal void SetHiddenPart(BasePart? part)
    {
        if (hiddenPart == part) return;
        hiddenPart = part; isHierarchyDirty = true;
    }

    private Model? hiddenCharacter;

    internal void SetHiddenCharacter(Model? character)
    {
        if (hiddenCharacter == character) return;
        hiddenCharacter = character;
        isHierarchyDirty = true;
    }

    internal RenderItem[] Capture()
    {
        if (isHierarchyDirty) return Rebuild();
        foreach (var part in dirty)
        {
            if (!slots.TryGetValue(part, out var index)) continue;
            var next = CapturePart(part);
            if (next is null || index < 0) return Rebuild();
            items[index] = next.Value;
        }
        dirty.Clear();
        return items;
    }

    private RenderItem[] Rebuild()
    {
        if (!hasScanned)
        {
            parts.UnionWith(workspace.GetDescendants().OfType<BasePart>());
            hasScanned = true;
            FullScans++;
        }
        var next = new List<RenderItem>();
        rebuildSlots.Clear();
        foreach (var part in parts)
        {
            if (part == hiddenPart || hiddenCharacter is not null && part.IsDescendantOf(hiddenCharacter)) continue;
            if (IsCharacterRoot(part)) continue;
            RenderItem? item = !dirty.Contains(part) && slots.TryGetValue(part, out var previousIndex)
                ? previousIndex < 0 ? null : items[previousIndex]
                : CapturePart(part);
            rebuildSlots.Add(part, item is null ? -1 : next.Count);
            if (item is not null) next.Add(item.Value);
        }
        items = next.ToArray();
        (slots, rebuildSlots) = (rebuildSlots, slots);
        rebuildSlots.Clear();
        dirty.Clear(); isHierarchyDirty = false;
        return items;
    }

    private static bool IsCharacterRoot(BasePart part) => part.Parent is Model model
        && (part.Name == "HumanoidRootPart" && model.GetAttribute("WoorfCharacter") is true
            || model.PrimaryPart == part && model.GetChildren().Any(child => child is Humanoid));

    private RenderItem? CapturePart(BasePart part)
    {
        CapturedParts++;
        var opacity = (float)(1 - part.Transparency);
        if (opacity == 0) return null;
        var frame = part.CFrame;
        var position = frame.Position; var right = frame.RightVector; var up = frame.UpVector; var back = frame.ZVector;
        var transform = new Matrix4x4(right.X, right.Y, right.Z, 0, up.X, up.Y, up.Z, 0,
            back.X, back.Y, back.Z, 0, position.X, position.Y, position.Z, 1);
        var size = part.Size;
        var isSphere = part is Part { Shape: PartType.Ball };
        var scale = isSphere ? new Vector3(MathF.Min(size.X, MathF.Min(size.Y, size.Z)) * 0.5f) : new Vector3(size.X, size.Y, size.Z);
        transform = Matrix4x4.CreateScale(scale) * transform;
        if (!IsFinite(transform) || scale.X <= 0 || scale.Y <= 0 || scale.Z <= 0) return null;
        var color = part.Anchored ? new Vector3(0.25f, 0.32f, 0.42f)
            : isSphere ? new Vector3(0.95f, 0.36f, 0.09f) : new Vector3(0.05f, 0.58f, 0.65f);
        if (part.ColorOverride is not null || part.GetAttribute("RenderColor") is Woorf.Engine.Datatypes.Color3)
        {
            var custom = part.Color;
            if (float.IsFinite(custom.R) && float.IsFinite(custom.G) && float.IsFinite(custom.B))
                color = Vector3.Clamp(new(custom.R, custom.G, custom.B), Vector3.Zero, Vector3.One);
        }
        return new(isSphere ? MeshShape.Sphere : MeshShape.Box, transform, color) { Opacity = opacity };
    }

    private static bool IsFinite(Matrix4x4 m) =>
        float.IsFinite(m.M11) && float.IsFinite(m.M12) && float.IsFinite(m.M13)
        && float.IsFinite(m.M21) && float.IsFinite(m.M22) && float.IsFinite(m.M23)
        && float.IsFinite(m.M31) && float.IsFinite(m.M32) && float.IsFinite(m.M33)
        && float.IsFinite(m.M41) && float.IsFinite(m.M42) && float.IsFinite(m.M43);

    public void Dispose() => workspace.DescendantMutated -= OnMutation;
}


