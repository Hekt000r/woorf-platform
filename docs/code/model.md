# Instances, values and script APIs

[Guide index](../README.md) · [Compatibility](../runtime-compatibility.md) · [Backend APIs](../backend-apis.md) · [Spatial types](../spatial-types.md)

## Trace a missing member

1. Check catalog membership, construction and defaults for the concrete type.
2. Trace the read, write and method paths separately. A property read that falls through to a same-named child can hide a missing binding.
3. Follow changes through notification, cloning and [replication](network.md). Verify saved or imported representations when applicable.
4. Exercise the API through Luau. Include the wrong receiver, invalid values and event timing where relevant.

- [ClassCatalog.cs](../../src/Woorf.Engine/DataModel/ClassCatalog.cs), [DataModel.cs](../../src/Woorf.Engine/DataModel/DataModel.cs) — Define supported inheritance, construction and service lookup. FindService leaves the graph untouched. GetService can attach a new singleton.
- [Instance.cs](../../src/Woorf.Engine/DataModel/Instance.cs) — Validate parenting and publish events. Clone copies the tree first and remaps references in a second pass. Destroy notifies the subtree before detaching it.
- [Instance.Metadata.cs](../../src/Woorf.Engine/DataModel/Instance.Metadata.cs), [ValueObject.cs](../../src/Woorf.Engine/DataModel/ValueObject.cs) — Manage tags, attribute changes and typed values. Value changes carry the new value while attribute notifications identify a key.
- [MarketplaceService.cs](../../src/Woorf.Engine/DataModel/MarketplaceService.cs) — The local game pass prompt immediately fires the completion signal with a false result. It does not initiate a purchase.
- [InstanceBindings.cs](../../src/Woorf.Engine/Scripting/InstanceBindings.cs), [InstanceBindings.Properties.cs](../../src/Woorf.Engine/Scripting/InstanceBindings.Properties.cs) — Start at Dispatch for operations and argument handling. Property lookup checks backend and network handlers before common members and child lookup.
- [CollectionTags.cs](../../src/Woorf.Engine/Scripting/CollectionTags.cs) — Track membership used by tag queries and change listeners.
- [BackendTypes.luau](../../src/Woorf.Engine/Scripting/BackendTypes.luau), [Tweens.luau](../../src/Woorf.Engine/Scripting/Tweens.luau) — Supply script-side constructors and tween behavior in the session bootstrap.
- [BackendBindings.cs](../../src/Woorf.Engine/Scripting/Backend/BackendBindings.cs), [BackendBindings.Methods.cs](../../src/Woorf.Engine/Scripting/Backend/BackendBindings.Methods.cs) — Dispatch specialized service and instance operations. Preserve the difference between an unhandled operation and a handled nil result.
- [BackendBindings.Badges.cs](../../src/Woorf.Engine/Scripting/Backend/BackendBindings.Badges.cs) — Inspect the explicit placeholder responses. Badge calls do not provide a hosted service.
- [BackendBindings.Tween.cs](../../src/Woorf.Engine/Scripting/Backend/BackendBindings.Tween.cs), [BackendBindings.RenderStep.cs](../../src/Woorf.Engine/Scripting/Backend/BackendBindings.RenderStep.cs) — Handle tween operations and ordered render callbacks. Bound callbacks can keep the session ticking.
- [BackendJson.cs](../../src/Woorf.Engine/Scripting/Backend/BackendJson.cs) — Convert between script tables and JSON. Exercise sparse and mixed-key inputs before changing table interpretation.
- [HierarchyCases.cs](../../tests/Woorf.Cli.Tests/DataModel/HierarchyCases.cs), [InstanceEventCases.cs](../../tests/Woorf.Cli.Tests/DataModel/InstanceEventCases.cs) — Check observable ancestry, cloning, destruction and event order.
- [BackendApiCases.cs](../../tests/Woorf.Cli.Tests/Scripting/BackendApiCases.cs), [BackendServiceCases.cs](../../tests/Woorf.Cli.Tests/Scripting/BackendServiceCases.cs), [BackendDatatypeCases.cs](../../tests/Woorf.Cli.Tests/Scripting/BackendDatatypeCases.cs) — Cover the script-visible service surface and value conversions.
- [LegacyBindingRegressionTests.cs](../../tests/Woorf.Cli.Tests/Scripting/LegacyBindingRegressionTests.cs) — Exercise legacy calls against the current binding dispatcher.

## Value representations

- [LuaValueCodec.cs](../../src/Woorf.Engine/Scripting/Values/LuaValueCodec.cs), [LuaTableValue.cs](../../src/Woorf.Engine/Scripting/Values/LuaTableValue.cs) — Marshal general values and table entries, resolving instance identifiers within the current session.
- [CFrameBindings.cs](../../src/Woorf.Engine/Scripting/Values/CFrameBindings.cs), [CFrameConstructionBindings.cs](../../src/Woorf.Engine/Scripting/Values/CFrameConstructionBindings.cs), [Vector3Bindings.cs](../../src/Woorf.Engine/Scripting/Values/Vector3Bindings.cs) — Separate spatial constructors from operations on existing values.
- [GuiValueCodec.cs](../../src/Woorf.Engine/Scripting/Values/GuiValueCodec.cs) — Map GUI-specific vectors, dimensions and related types through the bridge.
- [Vector3.cs](../../src/Woorf.Engine/Datatypes/Vector3.cs), [CFrame.cs](../../src/Woorf.Engine/Datatypes/CFrame.cs) — Use basis columns for transforms. Look points down negative Z. Components serialize translation followed by a row-major matrix. See [transform conventions](../cframe.md).
- [BrickColor.cs](../../src/Woorf.Engine/Datatypes/BrickColor.cs), [BrickColorPalette.cs](../../src/Woorf.Engine/Datatypes/BrickColorPalette.cs), [Color3.cs](../../src/Woorf.Engine/Datatypes/Color3.cs) — Separate palette numbers from palette positions and RGB channels. Unknown codes fall back to number 194.
- [Vector2.cs](../../src/Woorf.Engine/Datatypes/Vector2.cs), [Rect.cs](../../src/Woorf.Engine/Datatypes/Rect.cs), [UDim.cs](../../src/Woorf.Engine/Datatypes/UDim.cs) — Resolve offsets and parent-relative scales before hit testing. UDim2 lives with UDim.
- [FontFace.cs](../../src/Woorf.Engine/Datatypes/FontFace.cs), [GuiEnum.cs](../../src/Woorf.Engine/Datatypes/GuiEnum.cs), [GuiInputObject.cs](../../src/Woorf.Engine/Datatypes/GuiInputObject.cs) — Map font families, enum values and event payloads. GUI enum definitions must exist before the script constructors run.
- [NumberRange.cs](../../src/Woorf.Engine/Datatypes/NumberRange.cs), [SequenceValue.cs](../../src/Woorf.Engine/Datatypes/SequenceValue.cs), [PhysicalProperties.cs](../../src/Woorf.Engine/Datatypes/PhysicalProperties.cs) — Validate intervals, packed keypoints and contact coefficients. A color keypoint uses four floats and a numeric keypoint uses three.
- [BackendBindings.BrickColor.cs](../../src/Woorf.Engine/Scripting/Backend/BackendBindings.BrickColor.cs), [BackendBindings.Font.cs](../../src/Woorf.Engine/Scripting/Backend/BackendBindings.Font.cs) — Expose palette and font conversions to scripts.
- [BrickColorTests.cs](../../tests/Woorf.Cli.Tests/Scripting/BrickColorTests.cs), [Vector3Cases.cs](../../tests/Woorf.Cli.Tests/Scripting/Vector3Cases.cs), [CFrameCases.cs](../../tests/Woorf.Cli.Tests/Scripting/CFrameCases.cs) — Check constructors, component order and operations through the VM.

## Geometry and pivots

- [Workspace.cs](../../src/Woorf.Engine/DataModel/World/Workspace.cs), [Part.cs](../../src/Woorf.Engine/DataModel/World/Part.cs), [BasePart.cs](../../src/Woorf.Engine/DataModel/World/BasePart.cs) — Define gravity, primitive shape, dimensions and world transforms. The current camera is client-local.
- [BasePart.Color.cs](../../src/Woorf.Engine/DataModel/World/BasePart.Color.cs), [BasePart.Physics.cs](../../src/Woorf.Engine/DataModel/World/BasePart.Physics.cs), [BasePart.Touch.cs](../../src/Woorf.Engine/DataModel/World/BasePart.Touch.cs) — Separate appearance, material and velocity state from contact listeners. Disabling touch disconnects both touch signals.
- [Model.cs](../../src/Woorf.Engine/DataModel/World/Model.cs), [PivotMovement.cs](../../src/Woorf.Engine/DataModel/World/PivotMovement.cs), [PartBounds.cs](../../src/Woorf.Engine/DataModel/World/PartBounds.cs) — Resolve primary-part or automatic pivots, preserve relative offsets across moves and compute bounds in pivot space. See [pivots](../pivots.md) and [bounds](../bounds.md).
- [SurfaceJoints.cs](../../src/Woorf.Engine/DataModel/World/SurfaceJoints.cs) matches overlapping block faces. [BasePart.Joints.cs](../../src/Woorf.Engine/DataModel/World/BasePart.Joints.cs) exposes surfaces and assembly queries. [BackendApiCases.cs](../../tests/Woorf.Cli.Tests/Scripting/BackendApiCases.cs) exercises joint creation, anchoring, release and rotated contacts.
- [Attachment.cs](../../src/Woorf.Engine/DataModel/World/Attachment.cs), [RigidJoint.cs](../../src/Woorf.Engine/DataModel/World/RigidJoint.cs) — Represent local frames and linked parts. [HierarchyCases.cs](../../tests/Woorf.Cli.Tests/DataModel/HierarchyCases.cs) checks that Weld C0 and C1 remain independent after cloning.
- [PartCases.cs](../../tests/Woorf.Cli.Tests/DataModel/PartCases.cs), [PartCFrameCases.cs](../../tests/Woorf.Cli.Tests/DataModel/PartCFrameCases.cs), [PartPivotCases.cs](../../tests/Woorf.Cli.Tests/DataModel/PartPivotCases.cs) — Check primitive defaults and the distinction between part origin and pivot.
- [ModelPivotCases.cs](../../tests/Woorf.Cli.Tests/DataModel/ModelPivotCases.cs), [ModelBoundsCases.cs](../../tests/Woorf.Cli.Tests/DataModel/ModelBoundsCases.cs) — Cover nested changes, callback edits and the effect of pivot orientation on extents.

## Effects and sound

- [Beam.cs](../../src/Woorf.Engine/DataModel/Effects/Beam.cs), [Trail.cs](../../src/Woorf.Engine/DataModel/Effects/Trail.cs), [Fire.cs](../../src/Woorf.Engine/DataModel/Effects/Fire.cs) — Store effect state in the hierarchy. A script-visible property alone does not establish renderer support.
- [Explosion.cs](../../src/Woorf.Engine/DataModel/Effects/Explosion.cs), [ForceField.cs](../../src/Woorf.Engine/DataModel/Effects/ForceField.cs) — Evaluate nearby parts, hit notifications and protection rules. Direct health assignment and Humanoid.TakeDamage follow different paths.
- [Sound.cs](../../src/Woorf.Engine/DataModel/Effects/Sound.cs) — Tracks playback requests, revision changes and the Ended signal. Stop resets without emitting natural completion.
- [ParticleEmitter.cs](../../src/Woorf.Engine/DataModel/World/ParticleEmitter.cs) — Stores emission ranges and lifetime sequences.
- [BackendBindings.LegacyEffects.cs](../../src/Woorf.Engine/Scripting/Backend/BackendBindings.LegacyEffects.cs) — Connect legacy visual and sound properties to script reads, writes and calls.
- [SoundPlayback.cs](../../src/Woorf.Engine/Audio/SoundPlayback.cs) — Watches additions and removals, maintains one voice per sound and reports the earliest wakeup to the scheduler.
- [WaveClip.cs](../../src/Woorf.Engine/Audio/WaveClip.cs) — Resolve project-relative rbxasset paths and parse bounded WAV input. Missing or unsupported clips stop playback.
- [WindowsWave.cs](../../src/Woorf.Engine/Audio/WindowsWave.cs) — Owns Windows device output. Test playback timing independently from whether an output device is active.
- [SoundPlaybackTests.cs](../../tests/Woorf.Cli.Tests/DataModel/SoundPlaybackTests.cs) — Exercise playback state, timing and completion using real clip fixtures.
