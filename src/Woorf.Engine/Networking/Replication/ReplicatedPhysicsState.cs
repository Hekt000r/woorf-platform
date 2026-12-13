using Woorf.Engine.DataModel;
using Woorf.Engine.Datatypes;

namespace Woorf.Engine.Networking;

internal sealed record ReplicatedPhysicsState(Vector3 Linear, Vector3 Angular, bool CanCollide, PhysicalProperties? Material, double Gravity, PartType Shape = PartType.Block, bool CanTouch = true, bool CanQuery = true, string? SurfaceMaterial = null, double FallenPartsDestroyHeight = -500, bool FallHeightEnabled = true, int Surfaces = 0)
{
    internal static ReplicatedPhysicsState? Capture(Instance instance) => instance switch
    {
        BasePart part => new(part.AssemblyLinearVelocity, part.AssemblyAngularVelocity, part.CanCollide, part.CustomPhysicalProperties, 0, part is Part shaped ? shaped.Shape : PartType.Block, part.CanTouch, part.CanQuery, part.Material.Name, Surfaces: part.SurfaceBits),
        Workspace workspace => new(default, default, true, null, workspace.Gravity, FallenPartsDestroyHeight: workspace.FallenPartsDestroyHeight, FallHeightEnabled: workspace.FallHeightEnabled),
        _ => null,
    };
    internal void Apply(Instance instance, ReplicatedPhysicsState? previous)
    {
        if (instance is Workspace workspace)
        {
            workspace.Gravity = Gravity;
            workspace.FallenPartsDestroyHeight = FallenPartsDestroyHeight;
            workspace.FallHeightEnabled = FallHeightEnabled;
        }
        if (instance is not BasePart part) return;
        if (previous?.Surfaces != Surfaces) part.ApplySurfaces(Surfaces);
        if (part is Part shaped && (previous is null || Shape != previous.Shape)) shaped.Shape = Shape;
        if (previous is null || Linear != previous.Linear) part.AssemblyLinearVelocity = Linear;
        if (previous is null || Angular != previous.Angular) part.AssemblyAngularVelocity = Angular;
        if (previous is null || CanCollide != previous.CanCollide) part.CanCollide = CanCollide;
        if (previous is null || CanTouch != previous.CanTouch) part.CanTouch = CanTouch;
        if (previous is null || CanQuery != previous.CanQuery) part.CanQuery = CanQuery;
        if (previous is null || SurfaceMaterial != previous.SurfaceMaterial)
            part.Material = GuiEnum.From("Material", SurfaceMaterial ?? "Plastic");
        if (previous is null || Material != previous.Material) part.CustomPhysicalProperties = Material;
    }
    internal WirePhysicsState Encode() => new([Linear.X, Linear.Y, Linear.Z], [Angular.X, Angular.Y, Angular.Z], CanCollide, Material?.GetComponents(), Gravity, Shape, CanTouch, CanQuery, SurfaceMaterial, FallenPartsDestroyHeight, FallHeightEnabled, Surfaces);
}

internal sealed record WirePhysicsState(float[] Linear, float[] Angular, bool CanCollide, float[]? Material, double Gravity, PartType Shape = PartType.Block, bool CanTouch = true, bool CanQuery = true, string? SurfaceMaterial = null, double FallenPartsDestroyHeight = -500, bool FallHeightEnabled = true, int Surfaces = 0)
{
    internal ReplicatedPhysicsState Decode()
    {
        if (Linear.Length != 3 || Angular.Length != 3) throw new InvalidDataException("Invalid physics velocity.");
        return new(new(Linear[0], Linear[1], Linear[2]), new(Angular[0], Angular[1], Angular[2]), CanCollide,
            Material is null ? null : PhysicalProperties.FromComponents(Material), Gravity, Shape, CanTouch, CanQuery, SurfaceMaterial, FallenPartsDestroyHeight, FallHeightEnabled, Surfaces);
    }
}
