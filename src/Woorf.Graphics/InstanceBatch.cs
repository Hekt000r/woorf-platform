using System.Numerics;
using System.Runtime.InteropServices;

namespace Woorf.Graphics;

/// <summary>Reusable packed transform, normal and appearance data for one mesh shape.</summary>
public sealed class InstanceBatch
{
    /// <summary>Stride of one packed instance measured in floats.</summary>
    public const int FloatsPerInstance = 28;
    private float[] data = new float[32 * FloatsPerInstance];
    private RenderItem[] previous = new RenderItem[32];
    private int previousCount;
    /// <summary>Number of active instances in the current frame.</summary>
    public int Count { get; private set; }
    /// <summary>Reusable storage. Only Count times FloatsPerInstance values are active.</summary>
    public float[] Data => data;
    /// <summary>Starts a new frame without discarding allocated storage.</summary>
    public void Begin() { previousCount = Count; Count = 0; }

    /// <summary>Packs the next render item and grows storage as needed.</summary>
    /// <param name="item">Geometry, transform and appearance to append.</param>
    public void Append(RenderItem item)
    {
        if (Count == previous.Length)
        {
            Array.Resize(ref previous, previous.Length * 2);
            Array.Resize(ref data, previous.Length * FloatsPerInstance);
        }
        if (Count >= previousCount || previous[Count] != item)
        {
            var transform = item.Transform;
            if (!Matrix4x4.Invert(transform, out var inverse) || !float.IsFinite(transform.GetDeterminant()))
                throw new ArgumentException("Draw transforms must be finite and invertible.", nameof(item));
            var values = data.AsSpan(Count * FloatsPerInstance, FloatsPerInstance);
            MemoryMarshal.Write(MemoryMarshal.AsBytes(values[..16]), in transform);
            values[16] = inverse.M11; values[17] = inverse.M21; values[18] = inverse.M31;
            values[19] = inverse.M12; values[20] = inverse.M22; values[21] = inverse.M32;
            values[22] = inverse.M13; values[23] = inverse.M23; values[24] = inverse.M33;
            values[25] = item.Color.X; values[26] = item.Color.Y; values[27] = item.Color.Z;
            previous[Count] = item;
        }
        Count++;
    }
}
