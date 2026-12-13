using System.Runtime.InteropServices;
using System.Text;
using Woorf.Engine.Audio;
using Woorf.Engine.DataModel;
using Woorf.Engine.Scheduling;
using Woorf.Engine.Networking;
using Woorf.Engine.Physics;
using Woorf.Engine.Characters;
using static Woorf.Engine.Scripting.NativeMethods;

namespace Woorf.Engine.Scripting;

internal sealed class LuauSession : IDisposable
{
    private readonly InstanceBindings bindings;
    private readonly WriteOutput write;
    private readonly HostCall host;
    private readonly ReadClock readClock;
    private readonly nint handle;
    private readonly NativeCallbackLease? callbacks;
    private bool isDisposed;
    private readonly DataModel.DataModel game;
    private readonly IRuntimeClock clock;
    private double lastHeartbeat;
    private readonly ScriptLifecycle lifecycle;
    private readonly bool shouldKeepPreviewRunning;
    private bool hasLifecycleFailure;
    private bool hasFinishedFailure;
    private readonly PhysicsWorld? physics;
    private CharacterWorld? characters;
    private readonly NpcWorld? npcs;
    private readonly SoundPlayback audio;

    internal LuauSession(DataModel.DataModel game, IRuntimeClock clock, RuntimeEndpoint? endpoint = null)
    {
        this.game = game; this.clock = clock; lastHeartbeat = clock.ElapsedSeconds;
        shouldKeepPreviewRunning = endpoint is { IsClient: true, Host: LocalNetworkHost { IsInteractivePreview: true } };
        bindings = new InstanceBindings(game, endpoint);
        write = Write;
        host = bindings.Dispatch;
        readClock = () => clock.ElapsedSeconds;
        if (OperatingSystem.IsBrowser())
        {
            callbacks = NativeCallbackLease.Create(write, host, readClock, bindings.GetId(game), bindings.GetId(game.Workspace));
            handle = callbacks.Handle;
        }
        else handle = woorf_create(write, host, bindings.GetId(game), bindings.GetId(game.Workspace));
        if (handle == 0) throw new InvalidOperationException("Could not create Luau state.");
        bindings.AttachRuntime(handle);
        if (callbacks is null) woorf_set_clock(handle, readClock);
        try { InitializeScheduler(); }
        catch { bindings.Dispose(); CloseNative(); throw; }
        lifecycle = new ScriptLifecycle(game, this, endpoint?.IsClient == true);
        audio = new SoundPlayback(game, clock is MonotonicClock &&
            (endpoint is null or { IsClient: true } or { Host: LocalNetworkHost { IsInteractivePreview: true } }));
        if (endpoint?.IsClient != true)
        {
            physics = new PhysicsWorld((Workspace)game.Workspace, clock.ElapsedSeconds,
                endpoint?.Host is LocalNetworkHost { IsInteractivePreview: true });
            npcs = new NpcWorld(game,physics);
            bindings.AttachCharacters(player => GetCharacters().LoadCharacter(player));
        }
    }

    private void InitializeScheduler()
    {
        // Scripts share one chunk. GUI constructors need the generated enums before they run.
        var source = string.Join("\n",
            ReadScript("Scheduler"),
            ReadScript("ScriptLifecycle"),
            ReadScript("RemoteFunctions"),
            ReadScript("BindableFunctions"),
            ReadScript("ContextActions"),
            ReadScript("BackendTypes"),
            Datatypes.GuiEnums.GetInitializationSource(),
            ReadScript("GuiTypes"),
            ReadScript("Tweens"));
        var bytes = Encoding.UTF8.GetBytes(source);
        if (woorf_initialize_scheduler(handle, bytes, (nuint)bytes.Length) != 0)
            throw new InvalidOperationException("Could not initialize scheduler.");
    }

    private static string ReadScript(string name)
    {
        var resource = $"Woorf.Engine.Scripting.{name}.luau";
        using var stream = typeof(LuauSession).Assembly.GetManifestResourceStream(resource)
            ?? throw new InvalidOperationException($"Missing embedded script {resource}.");
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }

    internal int StartScripts(IEnumerable<Woorf.Engine.Projects.ProjectScript> scripts) => lifecycle.Start(scripts);
    internal int StartClientScripts() => lifecycle.Synchronize();
    internal void StopScript(Instance script) => woorf_stop_script(handle, bindings.GetId(script));

    internal int RunToCompletion(int startupStatus) =>
        Finish(startupStatus == 0 ? Drain() : startupStatus);

    private int Drain()
    {
        while (true)
        {
            var deadline = Step(clock.ElapsedSeconds);
            if (HasFailed) return 1;
            if (deadline < 0) return 0;
            var delay = deadline - clock.ElapsedSeconds;
            if (delay > 0) clock.Sleep(TimeSpan.FromSeconds(Math.Max(delay, 0.0000001)));
        }
    }

    internal void InitializeRemote(RemoteFunction remote)
    {
        if (woorf_initialize_remote(handle, bindings.GetId(remote)) != 0)
            throw new InvalidOperationException("Could not initialize RemoteFunction.");
    }

    internal double Step(double now)
    {
        if (lifecycle.Synchronize() != 0) { hasLifecycleFailure = true; return -1; }
        if (physics is not null && game.FindService("Players") is not null) GetCharacters().Synchronize(now);
        if (lifecycle.HasPending && lifecycle.Synchronize() != 0) { hasLifecycleFailure = true; return -1; }
        npcs?.Synchronize();
        var run = (RunService)game.GetService("RunService");
        var elapsed = now - lastHeartbeat;
        var isFrameDue = elapsed >= 1d / 60;
        if (isFrameDue)
        {
            bindings.RunRenderSteps(elapsed);
            run.Stepped.Fire(now, elapsed);
        }
        physics?.Advance(now);
        audio.Advance(now);
        if (isFrameDue)
        {
            lastHeartbeat = now;
            run.Heartbeat.Fire(elapsed);
        }
        var next = woorf_step(handle, now);
        var audioDeadline = audio.Advance(now);
        if (audioDeadline >= 0) next = next < 0 ? audioDeadline : Math.Min(next, audioDeadline);
        if (lifecycle.HasPending) return now;
        if (next >= 0 && physics?.NeedsSimulationTick == true) next = Math.Min(next, now + PhysicsWorld.FixedStep);
        if (run.Stepped.HasConnections || bindings.HasRenderBindings)
        {
            var nextFrame = Math.Max(now + 0.000001, lastHeartbeat + 1d / 60);
            return next < 0 ? nextFrame : Math.Min(next, nextFrame);
        }
        return next < 0 && run.Heartbeat.HasConnections ? now + 1d / 60 : next;
    }
    internal bool HasFailed => isDisposed ? hasFinishedFailure : hasLifecycleFailure
        || (shouldKeepPreviewRunning ? woorf_execution_failed(handle) : woorf_scheduler_failed(handle)) != 0;
    private CharacterWorld GetCharacters() => characters ??= new CharacterWorld(game, physics!, clock.ElapsedSeconds);
    internal int Finish(int status) { Dispose(); return status != 0 || HasFailed ? 1 : 0; }

    internal int Execute(string source, string filePath, Instance? script = null)
    {
        ObjectDisposedException.ThrowIf(isDisposed, this);
        var bytes = Encoding.UTF8.GetBytes(source);
        return woorf_run(handle, bytes, (nuint)bytes.Length, "@" + filePath, bindings.GetId(script));
    }

    private void Write(nint data, nuint length, int isError)
    {
        var text = Marshal.PtrToStringUTF8(data, checked((int)length));
        var writer = isError != 0 ? Console.Error : Console.Out;
        if (text is not null) game.RecordScriptOutput(text);
        writer.Write(text);
    }

    public void Dispose()
    {
        if (isDisposed) return;
        if (bindings.HasShutdown && woorf_execution_failed(handle) == 0)
        {
            bindings.BeginShutdown();
            var deadline = clock.ElapsedSeconds + 30;
            while (woorf_execution_failed(handle) == 0 && woorf_shutdown_pending(handle) > 0 && clock.ElapsedSeconds < deadline)
            {
                var next = Step(clock.ElapsedSeconds);
                if (next < 0) break;
                var delay = Math.Min(next, deadline) - clock.ElapsedSeconds;
                if (delay > 0) clock.Sleep(TimeSpan.FromSeconds(Math.Max(delay, 0.0000001)));
            }
        }
        hasFinishedFailure = HasFailed;
        characters?.Dispose();
        npcs?.Dispose();
        physics?.Dispose();
        audio.Dispose();
        lifecycle.Dispose();
        bindings.Dispose();
        CloseNative();
        GC.KeepAlive(write);
        GC.KeepAlive(host);
        GC.KeepAlive(readClock);
        isDisposed = true;
    }

    private void CloseNative() { if (callbacks is null) woorf_close(handle); else callbacks.Dispose(); }
}
