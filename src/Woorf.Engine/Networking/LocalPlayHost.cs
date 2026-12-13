using Woorf.Engine.DataModel;
using Woorf.Engine.Datatypes;
using Woorf.Engine.Projects;
using Woorf.Engine.Scheduling;

namespace Woorf.Engine.Networking;

/// <summary>Owns a local server and one client for interactive preview.</summary>
/// <remarks>Advance the supplied clock and call <see cref="Pump"/> once per frame. Dispose the host when play ends.</remarks>
public sealed class LocalPlayHost : IDisposable
{
    private readonly LocalNetworkHost host;
    private readonly Player authority;
    /// <summary>Gets the replicated client graph used for presentation.</summary>
    public DataModel.DataModel Game { get; }
    /// <summary>Gets the local player in the client graph.</summary>
    public Player Player { get; }
    /// <summary>Server startup result recorded before the interactive client joined.</summary>
    public int StartupStatus { get; }
    /// <summary>Whether any hosted session has reported failure.</summary>
    public bool HasFailed => host.HasFailed;

    /// <summary>Starts the server, enables character loading, connects a client and pumps the first frame.</summary>
    /// <param name="project">The authoritative server project.</param>
    /// <param name="clock">Shared time source for both endpoints.</param>
    /// <exception cref="InvalidOperationException">Server or client startup fails.</exception>
    public LocalPlayHost(LoadedProject project, IRuntimeClock clock)
    {
        host = new(project, clock) { IsInteractivePreview = true };
        try
        {
            ((Players)project.Game.GetService("Players")).CharacterAutoLoads = true;
            StartupStatus = host.Start();
            if (StartupStatus != 0) throw new InvalidOperationException("Server script startup failed.");
            authority = host.ConnectClient();
            Game = host.GetClientGame(authority);
            Player = ((Players)Game.GetService("Players")).LocalPlayer!;
            Pump();
        }
        catch { host.Dispose(); throw; }
    }

    /// <summary>Delivers queued messages, steps sessions and synchronizes replicas.</summary>
    /// <remarks>With 256 or more dynamic parts, physics advances at most two 120 Hz ticks per pump
    /// and reduces collision refinement for dense groups. Script timers continue on the supplied clock.</remarks>
    /// <returns>Zero on success or one when a session fails.</returns>
    public int Pump() => host.Pump();

    /// <summary>Applies movement, jump and reset requests to the authoritative character if present.</summary>
    /// <param name="direction">World-space movement input.</param>
    /// <param name="shouldJump">Request a jump.</param>
    /// <param name="shouldReset">Set the character's health to zero.</param>
    /// <param name="cameraHeading">Camera facing direction.</param>
    public void SendInput(Vector3 direction, bool shouldJump, bool shouldReset, Vector3 cameraHeading = default)
    {
        if (authority.Character?.FindFirstChild("Humanoid") is not Humanoid humanoid) return;
        humanoid.CameraHeading = cameraHeading;
        humanoid.Move(direction);
        if (shouldJump) humanoid.Jump = true;
        if (shouldReset) humanoid.Health = 0;
    }

    /// <summary>Equips or stows the server counterpart when available, otherwise the local tool.</summary>
    /// <param name="tool">Tool selected in the client inventory.</param>
    public void ToggleTool(Tool tool)
    {
        if (host.GetAuthorityTool(authority, tool) is { } original) PlayerInventory.Toggle(authority, original);
        else PlayerInventory.Toggle(Player, tool);
    }

    /// <summary>Forwards activation or release to both local and authoritative inventories.</summary>
    /// <param name="isDown">True to press and false to release.</param>
    public void UseTool(bool isDown)
    {
        PlayerInventory.Use(Player, isDown);
        PlayerInventory.Use(authority, isDown);
    }

    /// <summary>Shuts down both sessions and includes shutdown errors in the result.</summary>
    /// <param name="status">Exit status before shutdown.</param>
    /// <returns>Zero only if execution and shutdown both succeeded.</returns>
    public int Finish(int status) { Dispose(); return status != 0 || HasFailed ? 1 : 0; }
    /// <summary>Releases the underlying network host and its sessions.</summary>
    public void Dispose() => host.Dispose();
}
