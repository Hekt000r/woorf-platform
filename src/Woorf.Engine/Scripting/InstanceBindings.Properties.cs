using Woorf.Engine.DataModel;
using static Woorf.Engine.Scripting.NativeMethods;

namespace Woorf.Engine.Scripting;

internal sealed partial class InstanceBindings
{
    private static readonly HashSet<string> Methods =
    [
        "IsA", "GetChildren", "children", "GetDescendants", "GetFullName", "FindFirstChild",
        "FindFirstChildOfClass", "FindFirstChildWhichIsA", "FindFirstAncestor",
        "FindFirstAncestorOfClass", "FindFirstAncestorWhichIsA", "IsDescendantOf",
        "IsAncestorOf", "Clone", "Destroy", "Remove", "remove", "ClearAllChildren", "GetPropertyChangedSignal", "WaitForChild",
    ];

    private bool IsMethod(Instance instance, string name) =>
        Methods.Contains(name) || name == "clone" ||
        instance is Model && name is ("GetBoundingBox" or "GetExtentsSize" or "MoveTo") ||
        instance is BasePart or Model && name is ("GetPivot" or "PivotTo" or "MakeJoints" or "MakeJoint" or "BreakJoints") ||
        instance is BasePart && name is ("SetNetworkOwner" or "GetNetworkOwner" or "GetJoints" or "GetRootPart" or "GetConnectedParts" or "IsGrounded") ||
        instance == game && name is ("GetService" or "getService" or "service" or "FindService" or "IsLoaded");

    private int ReadProperty(nint state, Instance instance)
    {
        var property = ReadString(state, 2);
        if (backendBindings.TryRead(state, instance, property, out var backendResult)) return backendResult;
        if (networkBindings.TryRead(state, instance, property, out var result)) return result;
        if (Instance.IsSignalName(property)) return signalBindings.PushSignal(state, instance.GetSignal(property));
        if (IsMethod(instance, property))
        {
            woorf_push_method(state, property == "clone" ? "Clone" : property);
            return 1;
        }
        return property switch
        {
            "PivotOffset" when instance is BasePart part => CFrameBindings.Push(state, part.PivotOffset),
            "WorldPivot" when instance is Model model => CFrameBindings.Push(state, model.WorldPivot),
            "PrimaryPart" when instance is Model model => PushInstance(state, model.PrimaryPart),
            "CFrame" when instance is BasePart part => CFrameBindings.Push(state, part.CFrame),
            "CFrame" when instance.ClassName == "Folder" && instance.Name == "Terrain" && instance.Parent == game.Workspace
                => CFrameBindings.Push(state, Datatypes.CFrame.Identity),
            "Position" when instance is BasePart part => Vector3Bindings.Push(state, part.Position),
            "Size" when instance is BasePart part => Vector3Bindings.Push(state, part.Size),
            "Anchored" when instance is BasePart part => PushBoolean(state, part.Anchored),
            "Text" when instance is Message message => PushString(state, message.Text),
            "Visible" when instance is ForceField forceField => PushBoolean(state, forceField.Visible),
            "Icon" when instance is Mouse mouse => PushString(state, mouse.Icon),
            "Hit" when instance is Mouse mouse => CFrameBindings.Push(state, mouse.Hit),
            "Name" => PushString(state, instance.Name),
            "ClassName" or "className" => PushString(state, instance.ClassName),
            "Parent" => PushInstance(state, instance.Parent),
            "Archivable" => PushBoolean(state, instance.Archivable),
            "Workspace" when instance == game => PushInstance(state, game.Workspace),
            _ => PushInstance(state, instance.FindFirstChild(property) ??
                throw new InvalidOperationException($"{property} is not a valid member of {instance.ClassName} '{instance.Name}'.")),
        };
    }

    private int WriteProperty(nint state, Instance instance)
    {
        var property = ReadString(state, 2);
        if (backendBindings.TryWrite(state, instance, property)) return 0;
        switch (property)
        {
            case "PivotOffset" when instance is BasePart part: part.PivotOffset = CFrameBindings.Read(state, 3); break;
            case "WorldPivot" when instance is Model model: model.WorldPivot = CFrameBindings.Read(state, 3); break;
            case "PrimaryPart" when instance is Model model:
                var primary = ReadInstance(state, 3);
                if (primary is not null && primary is not BasePart)
                    throw new InvalidOperationException("PrimaryPart must be a BasePart or nil.");
                model.PrimaryPart = (BasePart?)primary;
                break;
            case "CFrame" when instance is BasePart part: part.CFrame = CFrameBindings.Read(state, 3); break;
            case "Position" when instance is BasePart part: part.Position = Vector3Bindings.Read(state, 3); break;
            case "Size" when instance is BasePart part: part.Size = Vector3Bindings.Read(state, 3); break;
            case "Anchored" when instance is BasePart part: part.Anchored = ReadBoolean(state, 3); break;
            case "Text" when instance is Message message: message.Text = ReadString(state, 3); break;
            case "Visible" when instance is ForceField forceField: forceField.Visible = ReadBoolean(state, 3); break;
            case "Icon" when instance is Mouse mouse: mouse.Icon = ReadString(state, 3); break;
            case "Name": instance.Name = ReadString(state, 3); break;
            case "Parent": instance.Parent = ReadInstance(state, 3); break;
            case "Archivable": instance.Archivable = ReadBoolean(state, 3); break;
            default: throw new InvalidOperationException($"Cannot assign member '{property}'.");
        }
        return 0;
    }
}
