using Woorf.Engine.DataModel;
using Woorf.Engine.Datatypes;

namespace Woorf.Engine.Physics;

internal sealed partial class PhysicsWorld
{
    private void OnMutation(Instance instance, string property)
    {
        if (property == "Parent")
        {
            MarkHierarchyChange(instance);
            if (!isHierarchyDirty || !isFixedPartsDirty)
                foreach (var descendant in instance.GetDescendants())
                {
                    MarkHierarchyChange(descendant);
                    if (isHierarchyDirty && isFixedPartsDirty) break;
                }
        }
        else if (instance is Humanoid && property == "Name") isHierarchyDirty = isFixedPartsDirty = true;
        else if (instance is RigidJoint || property == "Anchored") isFixedPartsDirty = true;
        else if (instance is BasePart part && property is ("CFrame" or "Size" or "Shape" or "CanTouch" or "CanCollide"
            or "AssemblyAngularVelocity" or "AssemblyLinearVelocity" or "CustomPhysicalProperties")
            && bodies.TryGetValue(part, out var body) && body.IsAnchored) dirtyStatic.Add(part);
    }

    private void MarkHierarchyChange(Instance instance)
    {
        if (instance is BasePart or Humanoid) isHierarchyDirty = isFixedPartsDirty = true;
        else if (instance is RigidJoint) isFixedPartsDirty = true;
    }
    private void Synchronize()
    {
        var changedTouchGeometry = new HashSet<BasePart>();
        var hierarchyChanged = isHierarchyDirty;
        if (isHierarchyDirty)
        {
            SynchronizeMembership();
        }
        var rebuild = isFixedPartsDirty || fixedParts is null || hierarchyChanged;
        if (rebuild)
        {
            RebuildAssemblies();
        }
        refreshStatic |= rebuild || dirtyStatic.Count > 0;
        foreach (var (part, body) in rebuild ? orderedBodies : dynamicEntries) SyncBody(part, body, changedTouchGeometry);
        if (rebuild) dynamicEntries = orderedBodies.Where(entry => !entry.Value.IsAnchored).ToArray();
        else foreach (var part in dirtyStatic)
            if (bodies.TryGetValue(part, out var body) && body.IsAnchored) SyncBody(part, body, changedTouchGeometry);
        dirtyStatic.Clear();
        if (hierarchyChanged || changedTouchGeometry.Count > 0) touches.Synchronize(bodies, changedTouchGeometry);
    }

    private void SynchronizeMembership()
    {
        var current = workspace.GetDescendants(static instance => instance is Tool { IsHeld: true })
            .OfType<BasePart>().Where(part => !part.IsDestroyed).ToArray();
        var membership = current.ToHashSet();
        foreach (var removed in bodies.Keys.Where(part => !membership.Contains(part)).ToArray())
        {
            bodies.Remove(removed); rotationLocked.Remove(removed); InvalidateContacts(removed); expectedStates.Remove(removed);
        }
        foreach (var added in current)
            if (!bodies.ContainsKey(added)) bodies.Add(added, new(++nextId));
        partsByBody = bodies.ToDictionary(entry => entry.Value, entry => entry.Key);
        orderedBodies = bodies.OrderBy(entry => entry.Value.Id).ToArray();
        isHierarchyDirty = false;
    }

    private void RebuildAssemblies()
    {
        var assemblies = new Dictionary<int, CompoundBody>();
        foreach (var body in bodies.Values) body.Compound = null;
        fixedParts = AnchoredAssemblies.FindParts(bodies.Keys, workspace.GetDescendants().OfType<RigidJoint>(), (part, root) =>
        {
            if (!assemblies.TryGetValue(root, out var compound)) assemblies[root] = compound = new();
            bodies[part].Compound = compound;
        });
        isFixedPartsDirty = false;
    }

    private void SyncBody(BasePart part, RigidBody body, HashSet<BasePart> changedTouchGeometry)
    {
        var state = Snapshot.Capture(part);
        var hasExpected = expectedStates.TryGetValue(part, out var expected);
        if (!hasExpected || state != expected) InvalidateContacts(part);
        if ((state.CanTouch || state.CanCollide || expected.CanTouch || expected.CanCollide)
            && (!hasExpected || state.Frame != expected.Frame || state.Size != expected.Size
            || state.Anchored != expected.Anchored || state.CanTouch != expected.CanTouch
            || state.CanCollide != expected.CanCollide || state.Shape != expected.Shape))
            changedTouchGeometry.Add(part);
        var isFixed = fixedParts!.Contains(part);
        var isRotationLocked = rotationLocked.Contains(part);
        if (body.IsAnchored && isFixed && state == expected && body.IsRotationLocked == isRotationLocked)
            return;
        expectedStates[part] = state;
        body.Frame = part.CFrame; body.Size = part.Size; body.IsAnchored = isFixed;
        if ((body.CanCollide || body.CanTouch) != (state.CanCollide || state.CanTouch))
        {
            bodyOrder.Reset();
            sweptOrder.Reset();
        }
        body.CanCollide = state.CanCollide; body.Material = part.CustomPhysicalProperties ?? PhysicalProperties.Default;
        body.CanTouch = part.CanTouch;
        if (hasExpected && body.Compound is { } assembly)
        {
            if (state.Linear != expected.Linear) assembly.RequestedLinearVelocity = state.Linear;
            if (state.Angular != expected.Angular) assembly.RequestedAngularVelocity = state.Angular;
        }
        // Keep the tangential velocity of an individual collider, including on the step a weld breaks.
        if (!hasExpected || state.Linear != expected.Linear || body.IsAnchored)
            body.LinearVelocity = state.Linear;
        body.AngularVelocity = state.Angular;
        body.Shape = part is Part shaped ? shaped.Shape : PartType.Block;
        body.IsRotationLocked = isRotationLocked;
        if (body.IsRotationLocked)
        {
            body.CharacterRotation = part.CFrame.Rotation;
            // Turning the avatar must not change its contact footprint.
            body.Frame = CFrame.Identity.WithPosition(part.Position);
        }
        body.UpdateBounds();
    }
}
