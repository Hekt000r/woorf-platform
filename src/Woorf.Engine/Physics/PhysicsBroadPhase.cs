using Woorf.Engine.Datatypes;

namespace Woorf.Engine.Physics;

internal static class PhysicsBroadPhase
{
    internal static bool Overlaps(RigidBody a, RigidBody b) => Overlaps(a.Minimum, a.Maximum, b.Minimum, b.Maximum);

    internal static bool Overlaps(Vector3 aMin, Vector3 aMax, Vector3 bMin, Vector3 bMax) =>
        aMin.X <= bMax.X + BoxCollision.Skin && bMin.X <= aMax.X + BoxCollision.Skin
        && aMin.Y <= bMax.Y + BoxCollision.Skin && bMin.Y <= aMax.Y + BoxCollision.Skin
        && aMin.Z <= bMax.Z + BoxCollision.Skin && bMin.Z <= aMax.Z + BoxCollision.Skin;
}
