var cliPath = Path.Combine(AppContext.BaseDirectory, "Woorf.Cli.dll");
return args switch
{
    [] => await DefaultSuite.RunAsync(cliPath),
    ["--case", var filter] => await ScriptCases.RunAsync(cliPath, filter),
    ["--camera"] => CameraTests.Run(),
    ["--context-actions"] => ContextActionTests.Run(),
    ["--shared-globals"] => SharedGlobalsTests.Run(),
    ["--bindable-function"] => BindableFunctionTests.Run(),
    ["--brickcolor"] => BrickColorTests.Run(),
    ["--roblox-import"] => RobloxImportTests.Run(),
    ["--tools"] => ToolTests.Run(),
    ["--network-lifecycle"] => NetworkLifecycleTests.Run(),
    ["--brickbattle-tools", var brickbattleProject] => BrickbattleToolTests.Run(brickbattleProject),
    ["--brickbattle-cascade", var graphicsProject, "--graphics"] => BrickbattleToolTests.RunVolley(graphicsProject, true, true, true),
    ["--brickbattle-cascade", var realtimeProject, "--wall-clock"] => BrickbattleToolTests.RunVolley(realtimeProject, true, true),
    ["--brickbattle-cascade", var cascadeProject] => BrickbattleToolTests.RunVolley(cascadeProject, true),
    ["--brickbattle-volley", var volleyProject] => BrickbattleToolTests.RunVolley(volleyProject),
    ["--brickbattle-collapse", var collapseProject] => BrickbattleToolTests.RunCollapse(collapseProject),
    ["--brickbattle-collapse", var renderCollapse, "--graphics"] => BrickbattleToolTests.RunCollapse(renderCollapse, true),
    ["--brickbattle-bridge", var bridgeProject] => BrickbattleBridgeTests.Run(bridgeProject),
    ["--physics-broad-phase"] => PhysicsBroadPhaseRegressionTests.Run(),
    ["--core-gui"] => CoreGuiTests.Run(),
    ["--arena"] => ArenaGameTests.Run(),
    ["--arena-engine"] => ArenaEngineTests.Run(),
    ["--character-animation"] => CharacterAnimationTests.Run(),
    ["--renderer-parity", var target] => RendererParityFixture.Export(target),
    ["--presentation"] => PresentationTests.Run(),
    ["--gui-editing"] => GuiEditingTests.Run(),
    ["--obby-hud"] => ObbyHudTests.Run(),
    ["--gui-layout"] => GuiLayoutTests.Run(),
    ["--browser-callbacks"] => BrowserCallbackTests.Run(),
    ["--gui-startup"] => GuiStartupTests.Run(),
    ["--gui-replication"] => GuiReplicationTests.Run(),
    ["--gui-text"] => GuiTextTests.Run(),
    ["--gui-input-payload"] => GuiInputPayloadTests.Run(),
    ["--gui-sizing"] => GuiSizingTests.Run(),
    ["--browser-export"] => BrowserExportTests.Run(),
    ["--gui-graphics"] => GuiGraphicsTests.Run(),
    ["--multiplayer-visible"] => await MultiplayerGraphicsTests.RunAsync(cliPath, true),
    ["--multiplayer-play"] => MultiplayerPlayTests.Run(),
    ["--multiplayer-input"] => await MultiplayerInputTests.RunAsync(cliPath),
    ["--sky"] => SkyTests.Run(),
    ["--sky-graphics"] => SkyGraphicsTests.Run(),
    ["--touch-replication"] => PhysicsTouchReplicationTests.Run(),
    ["--multiplayer-graphics"] => await MultiplayerGraphicsTests.RunAsync(cliPath),
    ["--obby"] => ObbyTests.Run(),
    ["--character-controller"] => CharacterControllerTests.Run(),
    ["--character-lifecycle"] => CharacterLifecycleTests.Run(),
    ["--character-view"] => CharacterViewTests.Run(),
    ["--character-input"] => CharacterViewTests.RunInput(),
    ["--character-replication"] => CharacterReplicationTests.Run(),
    ["--socket"] => await SocketTransportTests.RunAsync(cliPath),
    ["--character-graphics"] => await CharacterGraphicsTests.RunAsync(cliPath),
    ["--character-network"] => await CharacterNetworkTests.RunAsync(cliPath),
    ["--graphics-math"] => GraphicsMathTests.Run(),
    ["--graphics-scene"] => GraphicsSceneTests.Run(),
    ["--physics-isolation"] => PhysicsIsolationTests.Run(),
    ["--graphics"] => await RunGraphicsAsync(cliPath),
    ["--reference-game", var target] => await ReferenceGameTests.RunAsync(target),
    ["--reference-host", var target] => ReferenceGameTests.RunHost(target),
    ["--lifecycle", var target] => await ScriptLifecycleTests.RunAsync(target),
    ["--inbound", var target] => await InboundLimitTests.RunAsync(target),
    ["--identities", var target] => await StableIdentityTests.RunAsync(target),
    ["--persistence", var target] => await BackendPersistenceTests.RunAsync(target),
    ["--physics-clock"] => PhysicsClockTests.Run(),
    ["--physics-foundation"] => PhysicsFoundationTests.Run() == 0 ? 0 : 1,
    ["--physics-network", var target] => await PhysicsNetworkTests.RunAsync(target),
    _ => InvalidArguments()
};

static int InvalidArguments()
{
    Console.Error.WriteLine("Unknown test arguments. Run node woorf.mjs list for supported suites.");
    return 2;
}

static async Task<int> RunGraphicsAsync(string cliPath)
{
    var failures = GraphicsDeviceTests.Run() + GuiGraphicsTests.Run()
        + await GraphicsIntegrationTests.RunAsync(cliPath)
        + await CharacterGraphicsTests.RunAsync(cliPath)
        + SkyGraphicsTests.Run()
        + await MultiplayerGraphicsTests.RunAsync(cliPath)
        + await MultiplayerGraphicsTests.RunAsync(cliPath, true);
    return failures == 0 ? 0 : 1;
}
