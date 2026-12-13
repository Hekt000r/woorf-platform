using System.Numerics;

namespace Woorf.Graphics;

/// <summary>Primitive mesh selection for instanced rendering.</summary>
public enum MeshShape
{
    /// <summary>Box mesh with flat face normals.</summary>
    Box,
    /// <summary>Sphere mesh with smooth normals.</summary>
    Sphere,
}

/// <summary>Geometry, model transform and tint for one scene object.</summary>
/// <param name="Shape">Mesh used for the draw.</param>
/// <param name="Transform">Model-to-world matrix.</param>
/// <param name="Color">Tint or sample color.</param>
public readonly record struct RenderItem(MeshShape Shape, Matrix4x4 Transform, Vector3 Color)
{
    /// <summary>Alpha used to skip invisible items or select the transparent draw pass.</summary>
    public float Opacity { get; init; } = 1;
}
