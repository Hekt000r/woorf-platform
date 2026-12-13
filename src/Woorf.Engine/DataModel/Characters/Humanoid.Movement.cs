using Woorf.Engine.Datatypes;

namespace Woorf.Engine.DataModel;

public sealed partial class Humanoid
{
    private double walkSpeed = 16, jumpPower = 50;
    private Vector3 moveDirection;
    private bool shouldJump;

    /// <summary>Horizontal walking speed in studs per second.</summary>
    public double WalkSpeed
    {
        get => walkSpeed;
        set { ValidateMovementNumber(value); if (walkSpeed == value) return; walkSpeed = value; FirePropertyChanged("WalkSpeed"); }
    }
    /// <summary>Initial upward jump speed in studs per second.</summary>
    public double JumpPower
    {
        get => jumpPower;
        set { ValidateMovementNumber(value); if (jumpPower == value) return; jumpPower = value; FirePropertyChanged("JumpPower"); }
    }
    /// <summary>Requested horizontal movement with magnitude at most one.</summary>
    public Vector3 MoveDirection => moveDirection;
    /// <summary>Pending request cleared when the controller consumes it.</summary>
    public bool Jump
    {
        get => shouldJump;
        set
        {
            if (shouldJump == value) return;
            shouldJump = value;
            FirePropertyChanged("Jump");
        }
    }

    /// <summary>Projects finite input onto the horizontal plane and caps its length at one.</summary>
    /// <param name="direction">World-space input. The vertical component is ignored.</param>
    /// <exception cref="ArgumentException">A direction component is nonfinite.</exception>
    public void Move(Vector3 direction)
    {
        if (!float.IsFinite(direction.X) || !float.IsFinite(direction.Y) || !float.IsFinite(direction.Z))
            throw new ArgumentException("Movement direction must be finite.", nameof(direction));
        var horizontal = new Vector3(direction.X, 0, direction.Z);
        var maximum = MathF.Max(MathF.Abs(horizontal.X), MathF.Abs(horizontal.Z));
        if (maximum > 1) horizontal /= maximum;
        if (maximum > 1 || horizontal.Magnitude > 1) horizontal = horizontal.Unit;
        if (moveDirection == horizontal) return;
        moveDirection = horizontal;
        FirePropertyChanged("MoveDirection");
    }

    internal bool ConsumeJump()
    {
        var pending = shouldJump;
        Jump = false;
        return pending;
    }
    private static void ValidateMovementNumber(double value)
    {
        if (!double.IsFinite(value) || value < 0 || value > float.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(value), "Movement tuning must be finite and nonnegative.");
    }
}
