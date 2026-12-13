internal static class DefaultSuite
{
    internal static async Task<int> RunAsync(string cliPath)
    {
        var failedCount = await ScriptCases.RunAsync(cliPath);
        failedCount += await NetworkProjectTests.RunAsync(cliPath);
        failedCount += await ProjectTests.RunAsync(cliPath);
        failedCount += await ProjectValidationTests.RunAsync(cliPath);
        failedCount += RuntimeClockTests.Run();
        failedCount += LegacyBindingRegressionTests.Run();
        failedCount += SoundPlaybackTests.Run();
        failedCount += PhysicsClockTests.Run();
        failedCount += PhysicsFoundationTests.Run();
        failedCount += PhysicsBroadPhaseRegressionTests.Run();
        failedCount += PhysicsIsolationTests.Run();
        failedCount += GraphicsMathTests.Run();
        failedCount += PresentationTests.Run();
        failedCount += GraphicsSceneTests.Run();
        failedCount += PointerSceneRegressionTests.Run();
        failedCount += MultiplayerPlayTests.Run();
        failedCount += SkyTests.Run();
        failedCount += PhysicsTouchReplicationTests.Run();
        failedCount += CharacterControllerTests.Run();
        failedCount += CharacterCompatibilityTests.Run();
        failedCount += ObbyTests.Run();
        failedCount += ObbyHudTests.Run();
        failedCount += GuiLayoutTests.Run();
        failedCount += BrowserCallbackTests.Run();
        failedCount += GuiStartupTests.Run();
        failedCount += GuiReplicationTests.Run();
        failedCount += GuiTextTests.Run();
        failedCount += GuiEditingTests.Run();
        failedCount += GuiInputPayloadTests.Run();
        failedCount += GuiSizingTests.Run();
        failedCount += BrowserExportTests.Run();
        failedCount += CharacterLifecycleTests.Run();
        failedCount += CharacterViewTests.Run();
        failedCount += CharacterAnimationTests.Run();
        failedCount += ArenaEngineTests.Run();
        failedCount += ArenaGameTests.Run();
        failedCount += CharacterViewTests.RunInput();
        failedCount += CharacterReplicationTests.Run();
        failedCount += NetworkLifecycleTests.Run();
        failedCount += await SocketTransportTests.RunAsync(cliPath);
        failedCount += await SocketBackpressureTests.RunAsync(cliPath);
        failedCount += await SocketMetricsTests.RunAsync();
        failedCount += DirtyReplicationTests.Run();
        failedCount += AutomaticPivotReplicaTests.Run();
        failedCount += await BackendPersistenceTests.RunAsync(cliPath);
        failedCount += await ReferenceGameTests.RunAsync(cliPath);
        failedCount += await ScriptLifecycleTests.RunAsync(cliPath);
        failedCount += await InboundLimitTests.RunAsync(cliPath);
        failedCount += await StableIdentityTests.RunAsync(cliPath);
        failedCount += await PhysicsNetworkTests.RunAsync(cliPath);
        failedCount += await CharacterNetworkTests.RunAsync(cliPath);
        failedCount += await MultiplayerInputTests.RunAsync(cliPath);
        return failedCount == 0 ? 0 : 1;
    }
}
