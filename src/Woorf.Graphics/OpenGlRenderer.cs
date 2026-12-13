using System.Runtime.InteropServices;
using Woorf.Graphics.OpenGL;
using Woorf.Graphics.Platform;

namespace Woorf.Graphics;

/// <summary>Desktop scene renderer bound to a window's GL context.</summary>
public sealed class OpenGlRenderer : IDisposable
{
    private readonly OpenGlWindow window;
    private readonly Gl gl;
    private ShaderProgram? shader;
    private GpuMesh? box, sphere;
    private SkyboxRenderer? skyRenderer;
    private bool isDisposed;
    private readonly SceneDrawState state = new();
    /// <summary>Number of draw submissions recorded for the last frame.</summary>
    public int LastFrameDrawCalls { get; private set; }
    /// <summary>Graphics driver identification for diagnostics.</summary>
    public string DriverDescription { get; }

    /// <summary>Initializes GPU programs, meshes and sky resources for a window.</summary>
    /// <param name="window">Window owning the active OpenGL context.</param>
    public OpenGlRenderer(OpenGlWindow window)
    {
        this.window = window;
        window.MakeCurrent();
        gl = new Gl(window.GetProcedureAddress);
        DriverDescription = Marshal.PtrToStringAnsi(Gl.glGetString(0x1F02)) + " / " + Marshal.PtrToStringAnsi(Gl.glGetString(0x1F01));
        try
        {
            shader = new(gl, SceneShaders.Vertex, SceneShaders.Fragment);
            box = new(gl, MeshData.CreateBox()); sphere = new(gl, MeshData.CreateSphere());
            skyRenderer = new(gl);
            Gl.glEnable(0x0B71); Gl.glEnable(0x0B44);
            CheckErrors();
        }
        catch { Dispose(); throw; }
    }

    /// <summary>Draws the scene using the current viewport, camera and optional sky.</summary>
    /// <param name="items">Geometry for this frame.</param>
    /// <param name="camera">Viewpoint and projection.</param>
    /// <param name="sky">Optional background cube.</param>
    public void Draw(IReadOnlyList<RenderItem> items, PerspectiveCamera camera, Skybox? sky = null)
    {
        ObjectDisposedException.ThrowIf(isDisposed, this);
        LastFrameDrawCalls = 0;
        window.MakeCurrent();
        var (width, height) = window.GetSize();
        if (width == 0 || height == 0) return;
        Gl.glViewport(0, 0, width, height);
        var clear = SceneDrawState.ClearColor;
        Gl.glClearColor(clear.X, clear.Y, clear.Z, 1);
        Gl.glClear(0x4000 | 0x0100);
        if (sky is not null) { skyRenderer!.Draw(sky, camera, (float)width / height); LastFrameDrawCalls++; }
        state.Prepare(items, camera, (float)width / height);
        shader!.Use(); shader.SetMatrix("viewProjection", state.ViewProjection);
        shader.SetVector("eye", state.Eye);
        shader.SetFloat("opacity", 1);
        if (state.Boxes.Count > 0) { box!.Draw(state.Boxes); LastFrameDrawCalls++; }
        if (state.Spheres.Count > 0) { sphere!.Draw(state.Spheres); LastFrameDrawCalls++; }
        DrawTransparent();
        gl.BindVertexArray(0);
        CheckErrors();
    }

    private void DrawTransparent()
    {
        if (state.Transparent.Count == 0) return;
        Gl.glEnable(0x0BE2);
        Gl.glBlendFunc(0x0302, 0x0303);
        Gl.glDepthMask(0);
        try
        {
            foreach (var (item, _) in state.Transparent)
            {
                shader!.SetFloat("opacity", item.Opacity);
                var mesh = item.Shape == MeshShape.Sphere ? sphere! : box!;
                mesh.Draw(state.EncodeSingleItem(item));
                LastFrameDrawCalls++;
            }
        }
        finally
        {
            Gl.glDepthMask(1);
            Gl.glDisable(0x0BE2);
        }
    }

    /// <summary>Writes the current framebuffer to a bitmap before presentation.</summary>
    /// <param name="path">Output BMP path.</param>
    public void Capture(string path)
    {
        ObjectDisposedException.ThrowIf(isDisposed, this);
        window.MakeCurrent();
        var (width, height) = window.GetSize();
        if (width == 0 || height == 0) throw new InvalidOperationException("Cannot capture a minimized framebuffer.");
        var pixels = new byte[checked(width * height * 3)];
        Gl.glReadBuffer(0x0405); Gl.glPixelStorei(0x0D05, 1);
        Gl.glReadPixels(0, 0, width, height, 0x80E0, 0x1401, pixels);
        CheckErrors();
        FrameCapture.WriteBitmap(path, width, height, pixels);
    }

    private static void CheckErrors()
    {
        var error = Gl.glGetError();
        if (error != 0) throw new InvalidOperationException($"OpenGL error 0x{error:X}.");
    }
    /// <summary>Releases scene rendering resources on the context thread.</summary>
    public void Dispose()
    {
        if (isDisposed) return;
        window.MakeCurrent();
        skyRenderer?.Dispose(); sphere?.Dispose(); box?.Dispose(); shader?.Dispose();
        isDisposed = true;
    }
}
