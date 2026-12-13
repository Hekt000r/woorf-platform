internal static class ExampleProject
{
    internal static void CopyTo(string name, string destination)
    {
        var source = FindProject(name);
        foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(source, file);
            if (relative.Split(Path.DirectorySeparatorChar).Contains(".woorf")) continue;
            NetworkProjectTests.Write(destination, relative, File.ReadAllText(file));
        }
    }

    private static string FindProject(string name)
    {
        for (var path = new DirectoryInfo(AppContext.BaseDirectory); path != null; path = path.Parent)
        {
            var candidate = Path.Combine(path.FullName, "examples", name);
            if (File.Exists(Path.Combine(candidate, "woorf.project.json"))) return candidate;
        }
        throw new DirectoryNotFoundException($"Cannot find the example project '{name}' above {AppContext.BaseDirectory}.");
    }
}
