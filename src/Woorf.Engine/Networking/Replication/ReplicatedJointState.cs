using Woorf.Engine.DataModel;
using Woorf.Engine.Datatypes;

namespace Woorf.Engine.Networking;

internal sealed record ReplicatedJointState(BasePart? Part0, BasePart? Part1, CFrame C0, CFrame C1, bool Enabled)
{
    internal static ReplicatedJointState? Capture(Instance instance) => instance is RigidJoint j
        ? new(j.Part0, j.Part1, j.C0, j.C1, j.Enabled) : null;

    internal ReplicatedJointState Resolve(Func<Instance, Instance?> translate) => this with
    {
        Part0 = Part0 == null ? null : translate(Part0) as BasePart,
        Part1 = Part1 == null ? null : translate(Part1) as BasePart
    };

    internal void Apply(RigidJoint joint, ReplicatedJointState? previous)
    {
        if (previous == null || previous.Part0 != Part0) joint.Part0 = Part0;
        if (previous == null || previous.Part1 != Part1) joint.Part1 = Part1;
        if (previous == null || previous.C0 != C0) joint.C0 = C0;
        if (previous == null || previous.C1 != C1) joint.C1 = C1;
        if (previous == null || previous.Enabled != Enabled) joint.Enabled = Enabled;
    }

    internal WireJointState Encode(Func<Instance, int> identify) => new(
        Part0 == null ? 0 : identify(Part0), Part1 == null ? 0 : identify(Part1),
        C0.GetComponents(), C1.GetComponents(), Enabled);
}

internal sealed record WireJointState(int Part0, int Part1, float[] C0, float[] C1, bool Enabled)
{
    internal ReplicatedJointState Decode(Func<int, Instance?> find) => new(find(Part0) as BasePart,
        find(Part1) as BasePart, CFrame.FromComponents(C0), CFrame.FromComponents(C1), Enabled);
}
