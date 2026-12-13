using System.Runtime.InteropServices;
using System.Text;
using Woorf.Engine.DataModel;
using static Woorf.Engine.Scripting.NativeMethods;

namespace Woorf.Engine.Scripting;

internal sealed partial class InstanceBindings : IDisposable
{
    private readonly DataModel.DataModel game;
    private readonly SignalBindings signalBindings;
    private readonly NetworkBindings networkBindings;
    private readonly BackendBindings backendBindings;
    private readonly Dictionary<Instance, int> identifiers = [];
    private readonly Dictionary<int, Instance> instances = [];
    internal InstanceBindings(DataModel.DataModel game, Woorf.Engine.Networking.RuntimeEndpoint? endpoint = null)
    {
        this.game = game;
        var codec = new LuaValueCodec(GetId, id => instances.GetValueOrDefault(id));
        signalBindings = new SignalBindings(codec);
        networkBindings = new NetworkBindings(endpoint, codec, signalBindings);
        backendBindings = new BackendBindings(game, codec, signalBindings, endpoint);
    }

    internal void AttachRuntime(nint handle) { signalBindings.AttachRuntime(handle); backendBindings.AttachRuntime(handle); }
    public void Dispose() { backendBindings.Dispose(); signalBindings.Dispose(); }
    internal bool HasShutdown => backendBindings.HasShutdown;
    internal bool HasRenderBindings => backendBindings.HasRenderBindings;
    internal void RunRenderSteps(double elapsed) => backendBindings.RunRenderSteps(elapsed);
    internal void BeginShutdown() => backendBindings.BeginShutdown();
    internal void AttachCharacters(Action<Player> load) => backendBindings.AttachCharacters(load);

    internal int GetId(Instance? instance)
    {
        if (instance is null) return 0;
        if (identifiers.TryGetValue(instance, out var id)) return id;
        id = identifiers.Count + 1;
        identifiers.Add(instance, id);
        instances.Add(id, instance);
        return id;
    }

    internal int Dispatch(nint state, string operation)
    {
        signalBindings.EnterDispatch();
        try
        {
            if (operation.StartsWith("font_", StringComparison.Ordinal))
                return backendBindings.CallFont(state, operation);
            if (operation.StartsWith("brickcolor_", StringComparison.Ordinal))
                return backendBindings.CallBrickColor(state, operation);
            if (operation.StartsWith("cframe_", StringComparison.Ordinal))
                return CFrameBindings.Dispatch(state, operation);
            if (operation.StartsWith("vector3_", StringComparison.Ordinal))
                return Vector3Bindings.Dispatch(state, operation);
            if (operation is "signal_get" or "signal_set" or "connection_get" or "connection_set"
                or "Connect" or "Once" or "Disconnect")
                return signalBindings.Dispatch(state, operation);
            if (operation == "new") return Create(state);
            if (operation == "module_source") return ReadModuleSource(state);
            var instance = ReadInstance(state, 1) ?? throw new InvalidOperationException("Expected Instance self.");
            return operation switch
            {
                "get" => ReadProperty(state, instance),
                "set" => WriteProperty(state, instance),
                "tostring" => PushString(state, instance.Name),
                _ => CallMethod(state, instance, operation),
            };
        }
        catch (Exception error)
        {
            PushString(state, error.Message);
            return -1;
        }
        finally { signalBindings.ExitDispatch(); }
    }

    private int Create(nint state)
    {
        var className = ReadString(state, 1);
        var parent = ReadInstance(state, 2);
        var instance = Instance.Create(className);
        instance.Parent = parent;
        return PushInstance(state, instance);
    }

    private int ReadModuleSource(nint state)
    {
        var module = ReadInstance(state, 1);
        if (module?.ClassName != "ModuleScript")
            throw new InvalidOperationException("require expects a ModuleScript instance.");
        PushString(state, module.ScriptSource);
        PushString(state, "@" + module.GetFullName());
        return 2;
    }

    private int CallMethod(nint state, Instance instance, string method)
    {
        if (backendBindings.TryCall(state, instance, method, out var backendResult)) return backendResult;
        if (networkBindings.TryCall(state, instance, method, out var result)) return result;
        switch (method)
        {
            case "GetBoundingBox" when instance is Model model:
                var bounds = model.GetBoundingBox();
                CFrameBindings.Push(state, bounds.Frame);
                Vector3Bindings.Push(state, bounds.Size);
                return 2;
            case "GetExtentsSize" when instance is Model model:
                return Vector3Bindings.Push(state, model.GetExtentsSize());
            case "GetPivot" when instance is BasePart part: return CFrameBindings.Push(state, part.GetPivot());
            case "GetPivot" when instance is Model model: return CFrameBindings.Push(state, model.GetPivot());
            case "PivotTo" when instance is BasePart part: part.PivotTo(CFrameBindings.Read(state, 2)); return 0;
            case "PivotTo" when instance is Model model: model.PivotTo(CFrameBindings.Read(state, 2)); return 0;
            case "MoveTo" when instance is Model model: model.MoveTo(Vector3Bindings.Read(state, 2)); return 0;
            case "GetPropertyChangedSignal":
                return signalBindings.PushSignal(state, instance.GetPropertyChangedSignal(ReadString(state, 2)));
            case "IsA": return PushBoolean(state, instance.IsA(ReadString(state, 2)));
            case "GetChildren" or "children": return PushList(state, instance.GetChildren());
            case "GetDescendants": return PushList(state, instance.GetDescendants());
            case "GetFullName": return PushString(state, instance.GetFullName());
            case "FindFirstChild": return PushInstance(state, instance.FindFirstChild(ReadString(state, 2), ReadBoolean(state, 3, true)));
            case "FindFirstChildOfClass":
            case "FindFirstChildWhichIsA":
            case "FindFirstAncestor":
            case "FindFirstAncestorOfClass":
            case "FindFirstAncestorWhichIsA": return Find(state, instance, method);
            case "IsDescendantOf": return PushBoolean(state, instance.IsDescendantOf(RequireInstance(state, 2)));
            case "IsAncestorOf": return PushBoolean(state, RequireInstance(state, 2).IsDescendantOf(instance));
            case "Clone": return PushInstance(state, instance.Clone());
            case "Destroy": instance.Destroy(); return 0;
            case "Remove" or "remove":
                foreach (var item in instance.GetDescendants().Prepend(instance).ToArray())
                    if (!item.IsDestroyed) item.Parent = null;
                return 0;
            case "ClearAllChildren": instance.ClearAllChildren(); return 0;
            case "MakeJoints" or "MakeJoint" when instance is Model model: model.MakeJoints(); return 0;
            case "MakeJoints" or "MakeJoint" when instance is BasePart part:
                part.MakeJoints(backendBindings.ReadJointCandidates(state)); return 0;
            case "GetRootPart" when instance is BasePart part: return PushInstance(state, part.AssemblyRootPart);
            case "GetJoints" when instance is BasePart part: return PushList(state, part.GetJoints());
            case "GetConnectedParts" when instance is BasePart part:
                return PushList(state, part.GetConnectedParts(ReadBoolean(state, 2, true)));
            case "IsGrounded" when instance is BasePart part:
                return PushBoolean(state, part.Anchored || part.GetConnectedParts(true).Any(p => p.Anchored));
            case "BreakJoints" when instance is Model model: model.BreakJoints(); return 0;
            case "BreakJoints" when instance is BasePart part: part.BreakJoints(); return 0;
            case "SetNetworkOwner" when instance is BasePart part:
                var owner = ReadInstance(state, 2);
                if (owner is not null and not Player) throw new InvalidOperationException("Expected Player or nil.");
                part.SetNetworkOwner((Player?)owner); return 0;
            case "GetNetworkOwner" when instance is BasePart part: return PushInstance(state, part.GetNetworkOwner());
            case "GetService" or "getService" or "service" when instance == game: return PushInstance(state, game.GetService(ReadString(state, 2)));
            case "FindService" when instance == game: return PushInstance(state, game.FindService(ReadString(state, 2)));
            case "IsLoaded" when instance == game: return PushBoolean(state, true);
            default: throw new InvalidOperationException($"Unsupported method '{method}'.");
        }
    }

    private int Find(nint state, Instance instance, string method)
    {
        var target = ReadString(state, 2);
        var isAncestor = method.StartsWith("FindFirstAncestor", StringComparison.Ordinal);
        var isRecursive = method == "FindFirstChildWhichIsA" && ReadBoolean(state, 3, true);
        var candidates = isAncestor ? instance.GetAncestors() :
            isRecursive ? instance.GetDescendants() : instance.GetChildren();
        var match = candidates.FirstOrDefault(candidate => method.EndsWith("WhichIsA", StringComparison.Ordinal)
            ? candidate.IsA(target) : method.EndsWith("OfClass", StringComparison.Ordinal)
                ? candidate.ClassName == target : candidate.Name == target);
        return PushInstance(state, match);
    }

    private Instance RequireInstance(nint state, int index) => ReadInstance(state, index)
        ?? throw new InvalidOperationException("Expected Instance argument.");

    private Instance? ReadInstance(nint state, int index)
    {
        if (woorf_kind(state, index) == 0) return null;
        if (woorf_kind(state, index) != 3 || !instances.TryGetValue(woorf_get_id(state, index), out var instance))
            throw new InvalidOperationException("Expected Instance or nil.");
        return instance;
    }

    private static string ReadString(nint state, int index)
    {
        if (woorf_kind(state, index) != 2) throw new InvalidOperationException("Expected string argument.");
        var pointer = woorf_get_string(state, index, out var length);
        return Marshal.PtrToStringUTF8(pointer, checked((int)length))!;
    }

    private static bool ReadBoolean(nint state, int index, bool isOptional = false)
    {
        if (isOptional && woorf_kind(state, index) == 0) return false;
        if (woorf_kind(state, index) != 1) throw new InvalidOperationException("Expected boolean argument.");
        return woorf_get_bool(state, index) != 0;
    }

    private int PushInstance(nint state, Instance? instance)
    {
        woorf_push_instance(state, GetId(instance));
        return 1;
    }

    private int PushList(nint state, IEnumerable<Instance> values)
    {
        var ids = values.Select(GetId).ToArray();
        woorf_push_list(state, ids, ids.Length);
        return 1;
    }

    private static int PushString(nint state, string value)
    {
        var bytes = Encoding.UTF8.GetBytes(value);
        woorf_push_string(state, bytes, (nuint)bytes.Length);
        return 1;
    }

    private static int PushBoolean(nint state, bool value)
    {
        woorf_push_bool(state, value ? 1 : 0);
        return 1;
    }
}
