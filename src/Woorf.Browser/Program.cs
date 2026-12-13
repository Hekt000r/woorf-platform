using System.Runtime.InteropServices.JavaScript;
using System.Text.Json;
using Woorf.Engine.DataModel;
using Woorf.Engine.Networking;
using Woorf.Engine.Projects;
using Woorf.Engine.Scheduling;
using Woorf.Graphics;
using Woorf.Engine.Gui;
using Woorf.Presentation;

[assembly: System.Runtime.Versioning.SupportedOSPlatform("browser")]

return;

/// <summary>Exposes a single interactive session to the JavaScript browser host.</summary>
/// <remarks>Call <see cref="Start"/> before sending input or requesting frames.</remarks>
public static partial class BrowserApp
{
    private static LocalPlayHost? host;
    private static WorldView? world;
    private static ScenePacketEncoder encoder = new();
    private static CharacterViewer? viewer;
    private static readonly PerspectiveCamera camera = new();
    private static readonly BrowserClock clock = new();
    private static double previousTime;
    private static bool IsGameplayBlocked => gui.IsTextFocused || host!.Game.CoreOverlay.MenuIsOpen;
    private static GameCursor cursor = new();
    private static bool isCursorActive;
    private static ToolHotbar? hotbar;
    private static GuiScene gui = new();
    private static readonly List<GuiDrawCommand> previousGui = [];
    private static readonly JsonSerializerOptions frameJson = new() { Converters = { new GuiVectorJsonConverter() } };

    /// <summary>Replaces the current session and unpacks the game into the virtual filesystem.</summary>
    /// <param name="package">JSON containing a files object that maps relative paths to text contents.</param>
    /// <exception cref="InvalidDataException">A package path escapes the game directory.</exception>
    [JSExport]
    public static void Start(string package)
    {
        host?.Dispose(); world?.Dispose();
        gui = new();
        previousGui.Clear();
        cursor = new();
        isCursorActive = false;
        encoder = new();
        var directory = UnpackProject(package);
        clock.Now = 0; previousTime = 0;
        host = new LocalPlayHost(ProjectLoader.Load(directory), clock);
        hotbar = new ToolHotbar(host.Player, host.ToggleTool, host.UseTool);
        world = new WorldView(host.Game, host.Player);
        viewer = new CharacterViewer(host.Player, input => host.SendInput(input.MoveDirection, input.ShouldJump, input.ShouldReset, input.CameraHeading));
    }

    private static string UnpackProject(string package)
    {
        var directory = "/game";
        if (Directory.Exists(directory)) Directory.Delete(directory, true);
        Directory.CreateDirectory(directory);
        using var document = JsonDocument.Parse(package);
        foreach (var file in document.RootElement.GetProperty("files").EnumerateObject())
        {
            var path = Path.GetFullPath(Path.Combine(directory, file.Name));
            if (!path.StartsWith(directory + "/", StringComparison.Ordinal)) throw new InvalidDataException("Invalid package path.");
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, file.Value.GetString());
        }
        return directory;
    }

    /// <summary>Pumps simulation and prepares the next scene and GUI updates.</summary>
    /// <param name="now">Elapsed seconds since play started.</param>
    /// <param name="forward">Forward movement axis.</param>
    /// <param name="right">Rightward movement axis.</param>
    /// <param name="jump">Whether jump is pressed.</param>
    /// <param name="reset">Whether reset is pressed.</param>
    /// <param name="yaw">Horizontal camera input axis.</param>
    /// <param name="pitch">Vertical camera input axis.</param>
    /// <param name="width">Canvas width in pixels.</param>
    /// <param name="height">Canvas height in pixels.</param>
    /// <returns>JSON with scene metadata and changes since the last GUI frame. Read each opaque batch with <see cref="OpaqueInstances"/>.</returns>
    /// <exception cref="InvalidOperationException">No game is running or a script failed.</exception>
    [JSExport]
    public static string Frame(double now, float forward, float right, bool jump, bool reset,
        float yaw, float pitch, int width, int height)
    {
        if (host is null) throw new InvalidOperationException("Game has not started.");
        var frameTime = now - previousTime;
        var elapsed = (float)Math.Clamp(frameTime, 0, 0.1); previousTime = now; clock.Now = now;
        viewer!.ResizeCamera(width, height);
        viewer!.ApplyInput(camera, IsGameplayBlocked ? 0 : forward, IsGameplayBlocked ? 0 : right,
            !IsGameplayBlocked && jump, !IsGameplayBlocked && reset,
            IsGameplayBlocked ? 0 : yaw, IsGameplayBlocked ? 0 : pitch, elapsed);
        if (host.Pump() != 0) throw new InvalidOperationException("Game script failed.");
        viewer.Follow(camera, elapsed);
        cursor.Resize(width, height);
        var captured = world!.Capture(now, viewer.IsFirstPerson);
        return JsonSerializer.Serialize(new { scene = encoder.Encode(captured, camera, (float)width / height, binaryOpaque: true),
            gui = EncodeGui(gui.Capture(host.Player.FindFirstChild("PlayerGui"), width, height)
                .Concat(hotbar!.Capture(width, height, host.Game.CoreOverlay.IsBackpackEnabled && !host.Game.CoreOverlay.MenuIsOpen)).Concat(
                host.Game.CoreOverlay.Capture(((Players)host.Game.GetService("Players")).GetPlayers(),
                    width, height, frameTime, "Local", host.Game.ScriptOutput))
                .Concat(cursor.Draw(isCursorActive && (!viewer.IsFirstPerson || IsGameplayBlocked)))),
            position = host.Player.Character?.PrimaryPart?.Position.ToString() }, frameJson);
    }

    private static object EncodeGui(IEnumerable<GuiDrawCommand> commands)
    {
        var updates = new Dictionary<int, GuiDrawCommand>();
        var index = 0;
        foreach (var command in commands)
        {
            if (index == previousGui.Count) previousGui.Add(command);
            else if (previousGui[index] == command) { index++; continue; }
            else previousGui[index] = command;
            updates.Add(index++, command);
        }
        previousGui.RemoveRange(index, previousGui.Count - index);
        return new { count = index, updates };
    }

    /// <summary>Copies a mesh batch prepared by the latest <see cref="Frame"/> call.</summary>
    /// <param name="index">Zero for boxes or one for spheres.</param>
    /// <returns>Packed single-precision instance data for the active entries.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The index has no mesh batch.</exception>
    [JSExport]
    public static byte[] OpaqueInstances(int index)
    {
        var batch = encoder.GetOpaqueBatch(index);
        return System.Runtime.InteropServices.MemoryMarshal.AsBytes(
            batch.Data.AsSpan(0, batch.Count * InstanceBatch.FloatsPerInstance)).ToArray();
    }

    /// <summary>Serializes shared geometry for initialization.</summary>
    /// <returns>JSON containing the box and sphere meshes in batch order.</returns>
    [JSExport]
    public static string Meshes() => JsonSerializer.Serialize(new[] { MeshData.CreateBox(), MeshData.CreateSphere() });

    /// <summary>Serializes the shared shader programs for WebGL.</summary>
    /// <returns>JSON containing scene and sky shader sources.</returns>
    [JSExport]
    public static string Shaders() => JsonSerializer.Serialize(ShaderProfile.WebGlPrograms());

    private sealed class BrowserClock : IRuntimeClock
    {
        internal double Now;
        public double ElapsedSeconds => Now;
        public void Sleep(TimeSpan duration) => Now += duration.TotalSeconds;
    }
}

