using Woorf.Engine.DataModel;
using Woorf.Engine.Networking;
using static Woorf.Engine.Scripting.NativeMethods;

namespace Woorf.Engine.Scripting;

internal sealed partial class BackendBindings : IDisposable
{
    private readonly DataModel.DataModel game;
    private readonly LuaValueCodec codec;
    private readonly SignalBindings signals;
    private readonly RuntimeEndpoint? endpoint;
    private readonly CollectionTags tags;
    private readonly List<int> shutdown = [];
    private nint handle;
    internal BackendBindings(DataModel.DataModel game, LuaValueCodec codec, SignalBindings signals, RuntimeEndpoint? endpoint = null)
    {
        this.game = game; this.codec = codec; this.signals = signals; this.endpoint = endpoint;
        tags = new CollectionTags(game); tags.Attach();
    }
    internal void AttachRuntime(nint runtime) => handle = runtime;
    private object? Read(nint state, int index) => codec.ReadValue(state, index);
    private string Text(nint state, int index) => Read(state, index) as string ?? throw new InvalidOperationException("Expected string.");
    private double Number(nint state, int index) => Read(state, index) is double value ? value : throw new InvalidOperationException("Expected number.");
    private Instance Require(nint state, int index) => Read(state, index) as Instance ?? throw new InvalidOperationException("Expected Instance.");
    private int Push(nint state, object? value) { codec.Push(state, value); return 1; }
    private int List(nint state, IEnumerable<object?> values) => Push(state, new LuaTableValue(values.Select((value, index) => new KeyValuePair<object, object?>((double)index + 1, value)).ToArray()));

    internal bool TryRead(nint state, Instance instance, string property, out int result)
    {
        result = 1;
        if (instance.ClassName == "GamepadService" && property == "GamepadCursorEnabled")
        {
            Push(state, false);
            return true;
        }
        if (property == "VREnabled" && instance.ClassName is "VRService" or "UserInputService")
        {
            Push(state, false);
            return true;
        }
        if (instance.ClassName == "ChatInputBarConfiguration" && property == "IsFocused")
        {
            Push(state, false);
            return true;
        }
        if (instance is MarketplaceService marketplace && property == "PromptGamePassPurchaseFinished")
        {
            signals.PushSignal(state, marketplace.PromptGamePassPurchaseFinished);
            return true;
        }
        if (instance == game)
        {
            if (property is "PrivateServerId" or "VIPServerId") { Push(state, ""); return true; }
            if (property is "PrivateServerOwnerId" or "VIPServerOwnerId") { Push(state, 0d); return true; }
        }
        if (instance is ContextActionService actions && TryReadContextAction(state, actions, property)) return true;
        if(instance is UserInputService input)
        {
            if(!((RunService)game.GetService("RunService")).IsClient()) throw new InvalidOperationException("UserInputService is client-only.");
            if (property is "TouchEnabled" or "KeyboardEnabled" or "MouseEnabled")
            { Push(state, property != "TouchEnabled"); return true; }
            if (property == "GamepadEnabled") { Push(state, input.GamepadEnabled); return true; }
            if (input.HasInputSignal(property)) { signals.PushSignal(state, input.GetSignal(property)); return true; }
            if (property is "GetLastInputType" or "GetGamepadConnected" or "GetImageForKeyCode")
            { woorf_push_method(state, property); return true; }
            if(property is "InputBegan" or "InputEnded")
            { signals.PushSignal(state,property=="InputBegan"?input.InputBegan:input.InputEnded); return true; }
            if(property=="IsKeyDown") { woorf_push_method(state,property); return true; }
        }
        if (TryReadCoreGui(state, instance, property, out result)) return true;
        result = 1;
        if (TryReadGui(state, instance, property)) return true;
        if (TryReadCamera(state, instance, property)) return true;
        if (TryReadTween(state, instance, property)) return true;
        if (TryReadSky(state, instance, property)) return true;
        if (property == "TeamColor" && instance is Team team) { Push(state, team.TeamColor); return true; }
        if (property == "TeamColor" && instance is SpawnLocation spawn) { Push(state, spawn.TeamColor); return true; }
        if (instance is SpawnLocation location)
        {
            if (property == "Neutral") { Push(state, location.Neutral); return true; }
            if (property == "Enabled") { Push(state, location.Enabled); return true; }
            if (property == "Duration") { Push(state, (double)location.Duration); return true; }
        }
        if (property == "AutoAssignable" && instance is Team assignable) { Push(state, assignable.AutoAssignable); return true; }
        if (property == "ClockTime" && instance is Lighting lighting) { Push(state, lighting.ClockTime); return true; }
        if (property == "TeamColor" && instance is Player playerWithColor) { Push(state, playerWithColor.TeamColor); return true; }
        if (TryReadLegacy(state, instance, property)) return true;
        if (TryReadTools(state, instance, property)) return true;
        if (TryReadCharacter(state, instance, property)) return true;
        if (TryReadTouch(state, instance, property)) return true;
        if (PhysicsBindings.TryRead(state, instance, property, codec)) return true;
        if (instance is ScriptInstance script && property is "Enabled" or "Disabled" or "_RunContext")
        {
            Push(state, property == "_RunContext" ? (object)script.RunContext : property == "Enabled" ? script.Enabled : !script.Enabled);
            return true;
        }
        if (property == "AttributeChanged") { signals.PushSignal(state, instance.AttributeChanged); return true; }
        if (instance is ValueObject { ClassName: "BrickColorValue" } && property == "changed")
        { signals.PushSignal(state, instance.GetSignal("Changed")); return true; }
        if (instance is ValueObject value && property == "Value") { Push(state, value.Value); return true; }
        if (instance is BindableEvent bindable && property == "Event") { signals.PushSignal(state, bindable.Event); return true; }
        if (instance is Humanoid humanoid)
        {
            if (property is "Health" or "MaxHealth") { Push(state, property == "Health" ? humanoid.Health : humanoid.MaxHealth); return true; }
            if (property is "Died" or "HealthChanged") { signals.PushSignal(state, property == "Died" ? humanoid.Died : humanoid.HealthChanged); return true; }
            if (property == "Jumping") { signals.PushSignal(state, humanoid.Jumping); return true; }
        }
        if (instance is RunService run && property is "Heartbeat" or "Stepped")
        {
            signals.PushSignal(state, property == "Stepped" ? run.Stepped : run.Heartbeat);
            return true;
        }
        if (instance is RunService && property is "BindToRenderStep" or "UnbindFromRenderStep")
        {
            woorf_push_method(state, property);
            return true;
        }
        if (instance is Player player && property is "Team" or "Neutral") { Push(state, property == "Team" ? player.Team : player.Neutral); return true; }
        if (IsMethod(instance, property)) { woorf_push_method(state, property); return true; }
        return false;
    }

    private bool IsMethod(Instance instance, string name) => name is "SetAttribute" or "GetAttribute" or "GetAttributes" or "GetAttributeChangedSignal" or "AddTag" or "RemoveTag" or "HasTag" or "GetTags"
        || instance is BindableEvent && name == "Fire"
        || instance.ClassName == "BindableFunction" && name == "Invoke"
        || instance is Humanoid && name is "TakeDamage" or "Move"
        || instance is Player && name is "LoadCharacter" or "GetMouse" or "DistanceFromCharacter"
        || instance is BasePart && name == "GetTouchingParts"
        || instance is Sound && name is "Play" or "Stop" or "Pause" or "Resume"
        || instance is Players && name == "GetPlayerFromCharacter"
        || instance.ClassName == "CollectionService" && name is "AddTag" or "RemoveTag" or "HasTag" or "GetTags" or "GetTagged" or "GetAllTags" or "GetInstanceAddedSignal" or "GetInstanceRemovedSignal"
        || instance.ClassName == "HttpService" && name is "JSONEncode" or "JSONDecode"
        || instance.ClassName == "Debris" && name == "AddItem"
        || instance == game && name == "BindToClose"
        || instance.ClassName == "Teams" && name == "GetTeams"
        || instance.ClassName == "Team" && name == "GetPlayers"
        || instance == game.Workspace && name is "Raycast" or "_Raycast" or "Spherecast" or "_Spherecast"
        || instance == game.Workspace && name is "FindPartOnRay" or "FindPartsInRegion3" or "_FindPartsInRegion3"
        || instance.ClassName == "MarketplaceService" && name is "UserOwnsGamePassAsync" or "PromptGamePassPurchase"
        || instance.ClassName == "BadgeService" && IsBadgeMethod(name)
        || instance.ClassName == "DataStoreService" && name == "GetDataStore"
        || instance.ClassName == "GlobalDataStore" && name is "GetAsync" or "SetAsync" or "RemoveAsync" or "IncrementAsync" or "UpdateAsync";

    internal bool TryWrite(nint state, Instance instance, string property)
    {
        if (instance is GuiService guiService && property == "SelectedObject")
        {
            guiService.SelectedObject = Read(state, 3) switch
            {
                null => null,
                GuiInstance gui when gui.IsA("GuiObject") => gui,
                _ => throw new ArgumentException("Expected GuiObject or nil."),
            };
            return true;
        }
        if (TryWriteGui(state, instance, property)) return true;
        if (TryWriteCamera(state, instance, property)) return true;
        if (TryWriteSky(state, instance, property)) return true;
        if (property == "TeamColor" && instance is Team or Player)
        {
            var color = Read(state, 3) is Datatypes.BrickColor brick ? brick : throw new ArgumentException("Expected BrickColor.");
            if (instance is Team team) team.TeamColor = color;
            else ((Player)instance).TeamColor = color;
            return true;
        }
        if (property == "AutoAssignable" && instance is Team autoAssignable)
        {
            if (Read(state, 3) is not bool isAssignable) throw new ArgumentException("Expected boolean.");
            autoAssignable.AutoAssignable = isAssignable;
            return true;
        }
        if (property == "ClockTime" && instance is Lighting lightingTime)
        {
            if (Read(state, 3) is not double time) throw new ArgumentException("Expected number.");
            lightingTime.ClockTime = time;
            return true;
        }
        if (instance is SpawnLocation spawn)
        {
            switch (property)
            {
                case "TeamColor":
                    if (Read(state, 3) is not Datatypes.BrickColor color) throw new ArgumentException("Expected BrickColor.");
                    spawn.TeamColor = color;
                    return true;
                case "Neutral":
                    if (Read(state, 3) is not bool isNeutral) throw new ArgumentException("Expected boolean.");
                    spawn.Neutral = isNeutral;
                    return true;
                case "Enabled":
                    if (Read(state, 3) is not bool isEnabled) throw new ArgumentException("Expected boolean.");
                    spawn.Enabled = isEnabled;
                    return true;
                case "Duration":
                    if (Read(state, 3) is not double duration) throw new ArgumentException("Expected number.");
                    spawn.Duration = checked((int)duration);
                    return true;
            }
        }
        if (TryWriteLegacy(state, instance, property)) return true;
        if (TryWriteTool(state, instance, property)) return true;
        if (TryWriteCharacter(state, instance, property)) return true;
        if (TryWriteTouch(state, instance, property)) return true;
        if (PhysicsBindings.TryWrite(state, instance, property, codec)) return true;
        if (instance is ScriptInstance script && property is "Enabled" or "Disabled" or "_RunContext")
        {
            if (property == "_RunContext") script.RunContext = checked((int)Number(state, 3));
            else
            {
                if (Read(state, 3) is not bool enabled) throw new InvalidOperationException("Expected boolean.");
                script.Enabled = property == "Enabled" ? enabled : !enabled;
            }
            return true;
        }
        if (instance is ValueObject value && property == "Value") { value.Value = Read(state, 3); return true; }
        if (instance is Humanoid humanoid && property is "Health" or "MaxHealth")
        {
            if (property == "Health") humanoid.Health = Number(state, 3); else humanoid.MaxHealth = Number(state, 3);
            return true;
        }
        if (instance is Player player && property == "Team")
        {
            var team = Read(state, 3) as Instance;
            if (team is not null && team.ClassName != "Team") throw new InvalidOperationException("Expected Team.");
            player.Team = team; return true;
        }
        return false;
    }

    internal bool HasShutdown => shutdown.Count > 0;
    internal void BeginShutdown()
    {
        foreach (var reference in shutdown) codec.Invoke(handle, reference, []);
        foreach (var reference in shutdown) woorf_unref_callback(handle, reference);
        shutdown.Clear();
    }

    public void Dispose()
    {
        ClearRenderSteps();
        tags.Dispose();
        foreach (var reference in shutdown) woorf_unref_callback(handle, reference);
        shutdown.Clear();
    }
}
