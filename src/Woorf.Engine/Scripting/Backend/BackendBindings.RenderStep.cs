using Woorf.Engine.DataModel;
using static Woorf.Engine.Scripting.NativeMethods;

namespace Woorf.Engine.Scripting;

internal sealed partial class BackendBindings
{
    private sealed record RenderBinding(double Priority, int Callback);

    private readonly Dictionary<string, RenderBinding> renderSteps = [];
    private KeyValuePair<string, RenderBinding>[]? orderedRenderSteps;
    internal bool HasRenderBindings => renderSteps.Count != 0;

    private bool TryCallRenderStep(nint state, Instance instance, string method)
    {
        if (instance is not RunService run || method is not ("BindToRenderStep" or "UnbindFromRenderStep")) return false;
        if (!run.IsClient()) throw new InvalidOperationException("Render steps are only available on the client.");
        var name = Text(state, 2);
        if (method == "UnbindFromRenderStep")
        {
            RemoveRenderStep(name);
            return true;
        }
        var priority = Number(state, 3);
        if (!double.IsFinite(priority) || woorf_kind(state, 4) != 7)
            throw new ArgumentException("Expected a finite render priority and a callback.");
        RemoveRenderStep(name);
        renderSteps.Add(name, new(priority, woorf_ref_function(state, 4)));
        orderedRenderSteps = null;
        return true;
    }

    internal void RunRenderSteps(double elapsed)
    {
        if (!HasRenderBindings) return;
        var snapshot = orderedRenderSteps ??= renderSteps.OrderBy(entry => entry.Value.Priority).ToArray();
        object?[] arguments = [elapsed];
        foreach (var (name, binding) in snapshot)
            if (renderSteps.TryGetValue(name, out var current) && ReferenceEquals(current, binding))
                codec.Invoke(handle, binding.Callback, arguments);
    }

    private void RemoveRenderStep(string name)
    {
        if (!renderSteps.Remove(name, out var binding)) return;
        orderedRenderSteps = null;
        woorf_unref_callback(handle, binding.Callback);
    }

    private void ClearRenderSteps()
    {
        foreach (var binding in renderSteps.Values) woorf_unref_callback(handle, binding.Callback);
        renderSteps.Clear();
        orderedRenderSteps = null;
    }
}
