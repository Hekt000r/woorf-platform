using System.Numerics;

namespace Woorf.Graphics;

/// <summary>Six sky textures with a shared orientation and lazy image cache.</summary>
public sealed class Skybox
{
    /// <summary>Face identifiers in cube upload order.</summary>
    public IReadOnlyList<string> Faces { get; }
    /// <summary>Rotation angles in degrees.</summary>
    public Vector3 Orientation { get; }
    private SkyImage[]? images;

    /// <summary>Decodes and caches six equally sized square faces.</summary>
    /// <returns>Cached faces in cube upload order.</returns>
    /// <exception cref="InvalidDataException">Faces differ in dimensions or are not square.</exception>
    public IReadOnlyList<SkyImage> LoadImages()
    {
        if (images is not null) return images;
        var loaded = Faces.Select(SkyImage.Load).ToArray();
        if (loaded.Any(image => image.Width != loaded[0].Width || image.Height != image.Width))
            throw new InvalidDataException("Skybox images must be square and have equal dimensions.");
        return images = loaded;
    }

    /// <summary>Reports whether all faces load, treating file access and invalid data errors as unavailable.</summary>
    /// <returns>True after successful decoding or a cache hit.</returns>
    public bool TryLoadImages()
    {
        try { LoadImages(); return true; }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            return false;
        }
    }
    /// <summary>Copies exactly six identifiers and validates finite orientation angles.</summary>
    /// <param name="faces">Six cube face identifiers.</param>
    /// <param name="orientation">Finite rotation angles in degrees.</param>
    /// <exception cref="ArgumentException">The face set or orientation is invalid.</exception>
    public Skybox(IEnumerable<string> faces, Vector3 orientation)
    {
        var values = faces.ToArray();
        if (values.Length != 6 || values.Any(value => value is null)) throw new ArgumentException("A skybox requires six face images.");
        if (!float.IsFinite(orientation.X) || !float.IsFinite(orientation.Y) || !float.IsFinite(orientation.Z))
            throw new ArgumentException("Skybox orientation must be finite.");
        Faces = Array.AsReadOnly(values); Orientation = orientation;
    }
    /// <summary>Builds the inverse sky rotation for direction lookup.</summary>
    /// <returns>Rotation from world direction to texture direction.</returns>
    public Matrix4x4 GetInverseOrientation()
    {
        var radians = Orientation * (MathF.PI / 180);
        var rotation = Matrix4x4.CreateRotationY(radians.Y) * Matrix4x4.CreateRotationX(radians.X) * Matrix4x4.CreateRotationZ(radians.Z);
        return Matrix4x4.Transpose(rotation);
    }
}
