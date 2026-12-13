using Woorf.Engine.DataModel;
using Woorf.Engine.Datatypes;

namespace Woorf.Engine.Physics;

internal sealed partial class PhysicsWorld : IDisposable
{
    internal float Gravity => (float)workspace.Gravity;
    internal const double FixedStep = 1d / 120;
    private const int MaxSubstepsPerFrame = 30;
    private readonly Workspace workspace;
    private readonly PhysicsTouchTracker touches;
    private readonly PhysicsSolver solver = new();
    private readonly bool interactive;
    private readonly Dictionary<BasePart, RigidBody> bodies = [];
    private Dictionary<RigidBody, BasePart> partsByBody = [];
    private KeyValuePair<BasePart, RigidBody>[] orderedBodies = [];
    private KeyValuePair<BasePart, RigidBody>[] dynamicEntries = [];
    private readonly HashSet<BasePart> dirtyStatic = [];
    private bool refreshStatic = true;
    private readonly List<RigidBody> validBodies = [];
    private readonly List<RigidBody> staticBodies = [];
    private readonly List<(BasePart Part, RigidBody Body, Snapshot State)> originals = [];
    private bool isHierarchyDirty = true;
    private int nextId;
    private double previousTime, accumulator;
    private readonly HashSet<BasePart> rotationLocked = [];
    private readonly Dictionary<BasePart, List<PhysicsContact>> contacts = [];
    private readonly List<List<PhysicsContact>> usedContactBuffers = [];
    private readonly Dictionary<BasePart, Snapshot> expectedStates = [];
    private readonly PhysicsBodyOrder bodyOrder = new(static body => body.CanTouch || body.CanCollide);
    private readonly PhysicsBodyOrder sweptOrder = new(static body => body.CanTouch || body.CanCollide, swept: true);
    private HashSet<BasePart>? fixedParts;
    private bool isFixedPartsDirty = true;
    internal event Action<float>? BeforeStep;
    internal RigidBody? GetBody(BasePart part) => !part.IsDestroyed && part.IsDescendantOf(workspace) ? bodies.GetValueOrDefault(part) : null;
    internal void SetRotationLocked(BasePart part, bool value)
    {
        dirtyStatic.Add(part);
        if (value) rotationLocked.Add(part); else rotationLocked.Remove(part);
        if (bodies.TryGetValue(part, out var body)) body.IsRotationLocked = value;
    }
    internal IReadOnlyList<PhysicsContact> GetContacts(BasePart part) =>
        IsContactCurrent(part) && contacts.TryGetValue(part, out var found)
            ? found.Where(contact => IsContactCurrent(contact.Other)).ToArray() : [];
    private bool IsContactCurrent(BasePart part) => !part.IsDestroyed && part.CanCollide && part.IsDescendantOf(workspace)
        && expectedStates.TryGetValue(part, out var expected) && Snapshot.Capture(part) == expected;
    internal bool HasDynamicBodies => dynamicEntries.Length != 0;
    internal bool NeedsSimulationTick => isHierarchyDirty || isFixedPartsDirty || dirtyStatic.Count != 0 || HasDynamicBodies;
    internal PhysicsWorld(Workspace workspace, double now, bool interactive = false)
    {
        this.interactive = interactive;
        this.workspace = workspace; touches = new(workspace); previousTime = now;
        workspace.DescendantMutated += OnMutation;
    }

    private void InvalidateContacts(BasePart part)
    {
        if (!contacts.Remove(part, out var previous)) return;
        foreach (var contact in previous)
            if (contacts.TryGetValue(contact.Other, out var neighbors))
                neighbors.RemoveAll(other => other.Other == part);
        previous.Clear();
    }
    internal void Advance(double now)
    {
        Synchronize();
        originals.Clear();
        foreach (var (part, body) in dynamicEntries)
            originals.Add((part, body, Snapshot.Capture(part)));
        accumulator += Math.Clamp(now - previousTime, 0, 0.25);
        previousTime = now;
        if (originals.Count == 0)
        {
            accumulator = 0;
            touches.Publish();
            return;
        }
        // A stalled preview must not turn the next draw into another 30 dense solves.
        var densePreview = interactive && originals.Count >= 256;
        var ticks = Math.Floor((accumulator + 1e-9) / FixedStep);
        if (densePreview && ticks > 2) accumulator -= (ticks - 2) * FixedStep;
        accumulator = Math.Min(accumulator, FixedStep * MaxSubstepsPerFrame);
        while (accumulator + 1e-9 >= FixedStep)
        {
            BeforeStep?.Invoke((float)FixedStep);
            if (refreshStatic || isHierarchyDirty)
            {
                staticBodies.Clear();
                foreach (var (part, body) in orderedBodies)
                {
                    if (!body.IsAnchored || !CanStep(part, body)) continue;
                    if (body.IsRotationLocked) body.AngularVelocity = default;
                    staticBodies.Add(body);
                }
                solver.SynchronizeStatic(staticBodies);
                refreshStatic = false;
            }
            var valid = PrepareBodies((float)FixedStep);
            var result = solver.StepDynamic(valid, (float)workspace.Gravity, (float)FixedStep, bodyOrder, sweptOrder, touches, densePreview);
            CaptureContacts(result);
            accumulator = Math.Max(0, accumulator - FixedStep);
        }
        PublishMotion();
        touches.Publish();
    }

    private void PublishMotion()
    {
        HashSet<Model>? fallenAncestors = null;
        foreach (var (part, body, original) in originals)
        {
            if (part.IsDestroyed || !part.IsDescendantOf(workspace) || !IsFinite(body.Frame)) continue;
            if (Snapshot.Capture(part) != original) continue;
            var frame = body.PublishedFrame;
            var motion = body.Motion;
            expectedStates[part] = original with { Frame = frame, Linear = motion.LinearVelocity, Angular = motion.AngularVelocity };
            part.ApplyPhysicsState(frame, motion.LinearVelocity, motion.AngularVelocity);
            if (workspace.FallHeightEnabled && !part.Anchored && part.Position.Y < workspace.FallenPartsDestroyHeight
                && part.IsDescendantOf(workspace))
            {
                fallenAncestors ??= [];
                for (var ancestor = part.Parent; ancestor != workspace && ancestor != null; ancestor = ancestor.Parent)
                    if (ancestor is Model model) fallenAncestors.Add(model);
                part.Parent = null;
            }
        }
        if (fallenAncestors != null)
            foreach (var model in fallenAncestors.OrderByDescending(model => model.GetAncestors().Count()))
                if (model.IsDescendantOf(workspace) && !model.GetDescendants().Any(child => child is BasePart))
                    model.Parent = null;
    }

    private List<RigidBody> PrepareBodies(float step)
    {
        validBodies.Clear();
        foreach (var (part, body, _) in originals)
        {
            if (!CanStep(part, body)) continue;
            var force = default(Vector3);
            foreach (var child in part.ChildSpan)
                if (child is BodyVelocity mover) force += mover.CalculateForce(body.LinearVelocity, body.InverseMass, Gravity, step);
            if (force != default) body.LinearVelocity += force * (body.InverseMass * step);
            validBodies.Add(body);
        }
        return validBodies;
    }

    private bool CanStep(BasePart part, RigidBody body) => !part.IsDestroyed && part.IsDescendantOf(workspace)
        && IsFinite(body.Frame) && IsFinite(body.Size);

    private void CaptureContacts(IReadOnlyList<BodyContact> result)
    {
        // Keep each part's capacity across steps, especially for large shared floors.
        foreach (var buffer in usedContactBuffers) buffer.Clear();
        usedContactBuffers.Clear();
        foreach (var contact in result)
        {
            var a = partsByBody[contact.A]; var b = partsByBody[contact.B];
            BufferFor(a).Add(new(b, contact.Point, contact.Normal * -1, contact.Separation));
            BufferFor(b).Add(new(a, contact.Point, contact.Normal, contact.Separation));
        }

        List<PhysicsContact> BufferFor(BasePart part)
        {
            if (!contacts.TryGetValue(part, out var buffer)) contacts[part] = buffer = [];
            if (buffer.Count == 0) usedContactBuffers.Add(buffer);
            return buffer;
        }
    }
    private readonly record struct Snapshot(CFrame Frame, Vector3 Size, Vector3 Linear, Vector3 Angular, bool Anchored, bool CanCollide, PhysicalProperties? Material, PartType Shape, bool CanTouch)
    {
        internal static Snapshot Capture(BasePart part) => new(part.CFrame, part.Size, part.AssemblyLinearVelocity,
            part.AssemblyAngularVelocity, part.Anchored, part.CanCollide, part.CustomPhysicalProperties, part is Part shaped ? shaped.Shape : PartType.Block, part.CanTouch);
    }
    private static bool IsFinite(Vector3 value) => float.IsFinite(value.X) && float.IsFinite(value.Y) && float.IsFinite(value.Z);
    private static bool IsFinite(CFrame value) => IsFinite(value.Position) && IsFinite(value.RightVector) && IsFinite(value.UpVector) && IsFinite(value.ZVector);
    public void Dispose() { workspace.DescendantMutated -= OnMutation; touches.Dispose(); }
}
