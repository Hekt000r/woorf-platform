namespace Woorf.Graphics;

/// <summary>Adapts shared shader sources to the browser graphics profile.</summary>
public static class ShaderProfile
{
    /// <summary>Converts the desktop GLSL header to WebGL precision and version declarations.</summary>
    /// <param name="source">Desktop shader source.</param>
    /// <returns>Source adapted for the WebGL compiler.</returns>
    public static string ForWebGl(string source) => source.Replace("#version 330 core",
        "#version 300 es\nprecision highp float;\nprecision highp int;", StringComparison.Ordinal);

    /// <summary>Returns paired scene and sky shader sources for browser initialization.</summary>
    /// <returns>Serializable program definitions.</returns>
    public static object WebGlPrograms() => new
    {
        scene = new { vertex = ForWebGl(SceneShaders.Vertex), fragment = ForWebGl(SceneShaders.Fragment) },
        sky = new { vertex = ForWebGl(SkyShaders.Vertex), fragment = ForWebGl(SkyShaders.Fragment) },
        stride = InstanceBatch.FloatsPerInstance,
    };
}
