using Woorf.Engine.DataModel;
using Woorf.Engine.Datatypes;
using Woorf.Engine.Physics;

namespace Woorf.Engine.Characters;

internal sealed class CharacterController : IDisposable
{
    private readonly PhysicsWorld world;
    private readonly Part collider;
    private readonly Humanoid humanoid;
    private bool isDisposed, isJumping;
    private const float WalkableNormalY = 0.7f;

    internal CharacterController(PhysicsWorld world, Part collider, Humanoid humanoid)
    {
        this.world = world; this.collider = collider; this.humanoid = humanoid;
        world.SetRotationLocked(collider, true);
        world.BeforeStep += BeforeStep;
    }

    internal bool IsGrounded => !isDisposed && TryGetSupport(out _);
    internal void SetMoveDirection(Vector3 direction) => humanoid.Move(direction);
    internal void RequestJump() => humanoid.Jump = true;

    private bool TryGetSupport(out Vector3 normal)
    {
        normal = default;
        var body = world.GetBody(collider);
        if (body is null || collider.Anchored || humanoid.Health <= 0) return false;
        foreach (var contact in world.GetContacts(collider))
        {
            if (contact.Normal.Y < WalkableNormalY || body.LinearVelocity.Dot(contact.Normal) > 1) continue;
            if (contact.Normal.Y > normal.Y) normal = contact.Normal;
        }
        return normal.Y >= WalkableNormalY;
    }

    private void BeforeStep(float elapsed)
    {
        var shouldJump = humanoid.ConsumeJump();
        var body = world.GetBody(collider);
        if (body is null || collider.Anchored)
        {
            SetJumping(false);
            return;
        }
        var desired = humanoid.Health > 0 ? humanoid.MoveDirection * (float)humanoid.WalkSpeed : default;
        var isGrounded = TryGetSupport(out var support);
        var velocityY = body.LinearVelocity.Y;
        if (isGrounded)
        {
            var projected = desired - support * desired.Dot(support);
            if (projected.Magnitude > 1e-6f) projected = projected.Unit * desired.Magnitude;
            desired = projected;
            velocityY = desired.Y;
        }
        var startsJump = shouldJump && isGrounded && humanoid.JumpPower > 0;
        // Studio's first 240 Hz sample is 1.06 times JumpPower. Align the
        // midpoint velocity of our semi-implicit step with that trajectory.
        if (startsJump) velocityY = (float)humanoid.JumpPower * 1.06f + world.Gravity * (elapsed / 2 + 1f / 480);
        desired = ClipAgainstWalls(desired);
        body.LinearVelocity = new(desired.X, velocityY, desired.Z);
        Rotate(body, elapsed);
        SetJumping(startsJump || isJumping && !isGrounded && velocityY > 0 && humanoid.Health > 0);
    }

    private void SetJumping(bool active)
    {
        if (isJumping == active) return;
        isJumping = active;
        humanoid.Jumping.Fire(active);
    }

    private void Rotate(RigidBody body, float elapsed)
    {
        if (!humanoid.AutoRotate || humanoid.Health <= 0) return;
        var heading = humanoid.CameraHeading;
        if (heading.X == 0 && heading.Z == 0) heading = humanoid.MoveDirection;
        if (heading.X * heading.X + heading.Z * heading.Z < 1e-6f) return;
        var forward = body.CharacterRotation.LookVector;
        var current = MathF.Atan2(-forward.X, -forward.Z);
        var target = MathF.Atan2(-heading.X, -heading.Z);
        var delta = MathF.IEEERemainder(target - current, MathF.Tau);
        if (MathF.Abs(delta) < 1e-5f) return;
        var turn = Math.Clamp(delta, -10 * elapsed, 10 * elapsed);
        body.CharacterRotation = CFrame.FromAxisAngle(new(0, 1, 0), current + turn);

    }

    private Vector3 ClipAgainstWalls(Vector3 desired)
    {
        foreach (var contact in world.GetContacts(collider))
        {
            if (contact.Normal.Y >= WalkableNormalY) continue;
            var horizontal = new Vector3(contact.Normal.X, 0, contact.Normal.Z);
            if (horizontal.Magnitude < 1e-6f) continue;
            var normal = horizontal.Unit;
            var inward = desired.Dot(normal);
            if (inward < 0) desired -= normal * inward;
        }
        return desired;
    }

    public void Dispose()
    {
        if (isDisposed) return;
        world.BeforeStep -= BeforeStep;
        world.SetRotationLocked(collider, false);
        isDisposed = true;
    }
}
