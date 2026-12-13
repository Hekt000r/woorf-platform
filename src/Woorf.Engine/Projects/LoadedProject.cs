using Woorf.Engine.DataModel;
using GameDataModel = Woorf.Engine.DataModel.DataModel;

namespace Woorf.Engine.Projects;

/// <summary>Associates Luau source with its instance in the loaded hierarchy.</summary>
/// <param name="Instance">The script object in the game graph.</param>
/// <param name="Source">Source text to compile.</param>
/// <param name="FilePath">Source identifier used for ordering and diagnostics.</param>
public sealed record ProjectScript(Instance Instance, string Source, string FilePath);

/// <summary>A mutable project graph ready for a runtime session.</summary>
/// <param name="Game">The graph that receives runtime mutations.</param>
/// <param name="Scripts">Script sources associated with this graph.</param>
public sealed record LoadedProject(GameDataModel Game, IReadOnlyList<ProjectScript> Scripts);
