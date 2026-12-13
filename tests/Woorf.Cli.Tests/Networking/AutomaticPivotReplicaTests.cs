using Woorf.Engine.DataModel;
using Woorf.Engine.Datatypes;
using Woorf.Engine.Networking;

static class AutomaticPivotReplicaTests
{
    internal static int Run()
    {
        const string name = "automatic replica pivots track descendant movement";
        try
        {
            CheckPivotReplication();
            Console.WriteLine($"PASS {name}");
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine($"FAIL {name}: {error.Message}");
            return 1;
        }
    }

    private static void CheckPivotReplication()
    {
        var server = new DataModel();
        var client = new DataModel();
        var outer = new Model { Parent = server.Workspace };
        var inner = new Model { Parent = outer };
        var part = new Part { Parent = inner };
        var fixedModel = new Model { Parent = outer, WorldPivot = CFrame.Identity };
        var fixedPart = new Part { Parent = fixedModel };
        using var map = new ReplicaMap(server, client);
        map.Synchronize();

        part.Position = new Vector3(12, 0, 0);
        fixedPart.Position = new Vector3(12, 0, 0);
        map.Synchronize();

        foreach (var model in new[] { outer, inner })
        {
            var pivot = ((Model)map.ToClient(model)!).GetPivot().Position;
            if (pivot != new Vector3(12, 0, 0))
                throw new Exception($"Automatic replica pivot stayed at {pivot} after its descendant moved.");
        }
        if (((Model)map.ToClient(fixedModel)!).GetPivot() != CFrame.Identity)
            throw new Exception("Moving a descendant replaced the explicit replica pivot.");
    }
}
