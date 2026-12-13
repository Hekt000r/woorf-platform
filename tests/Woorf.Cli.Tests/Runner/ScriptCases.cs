using System.Diagnostics;
using ScriptCase = (string Name, string? Source, int Exit, string Output, string Error);

internal static class ScriptCases
{
    private static IEnumerable<ScriptCase> GetCases() =>
    [
        ("prints hello world", "print(\"hello world\")", 0, "hello world\n", ""),
        ("compiles Luau syntax", "local n: number = 0\nfor i = 1, 3 do n += i end\nprint(n)", 0, "6\n", ""),
        ("reports syntax errors", "local =", 1, "", ":1:"),
        ("reports runtime errors", "error('intentional failure')", 1, "", "intentional failure"),
        ("requires a file argument", null, 2, "", "Usage:"),
        ("reports missing files", "MISSING_FILE", 1, "", "missing.luau"),
        ("preserves UTF-8 output", "print('cześć 世界')", 0, "cześć 世界\n", ""),
        .. Vector3Cases.GetCases(),
        .. CFrameCases.GetCases(),
        .. PartCases.GetCases(),
        .. PartCFrameCases.GetCases(),
        .. HierarchyCases.GetCases(),
        .. SignalCases.GetCases(),
        .. SkyCases.GetCases(),
        .. PhysicsTouchCases.GetCases(),
        .. PartPivotCases.GetCases(),
        .. ModelPivotCases.GetCases(),
        .. ModelBoundsCases.GetCases(),
        .. InstanceEventCases.GetCases(),
        .. SchedulerCases.GetCases(),
        .. BackendApiCases.GetCases(),
        .. RuntimeSafetyCases.GetCases(),
        .. PhysicsCases.GetCases(),
        .. PhysicsShapeCases.GetCases(),
        .. CharacterBindingCases.GetCases(),
        .. GuiApiCases.GetCases(),
        .. LegacyPhysicsEffectCases.GetCases(),
    ];

    internal static async Task<int> RunAsync(string cliPath, string? filter = null)
    {
        var cases = GetCases().Where(test => filter is null ||
            test.Name.Contains(filter, StringComparison.OrdinalIgnoreCase)).ToArray();
        if (cases.Length == 0)
        {
            Console.Error.WriteLine("No test cases matched the filter.");
            return 1;
        }

        var failedCount = 0;
        foreach (var test in cases)
        {
            var scriptPath = Path.Combine(Path.GetTempPath(), $"woorf-{Guid.NewGuid():N}.luau");
            try
            {
                if (test.Source is not null && test.Source != "MISSING_FILE")
                    File.WriteAllText(scriptPath, test.Source);
                var start = new ProcessStartInfo("dotnet")
                {
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                };
                start.ArgumentList.Add(cliPath);
                if (test.Source is not null)
                    start.ArgumentList.Add(test.Source == "MISSING_FILE" ? "missing.luau" : scriptPath);
                using var process = Process.Start(start)!;
                var outputTask = process.StandardOutput.ReadToEndAsync();
                var errorTask = process.StandardError.ReadToEndAsync();
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
                try { await process.WaitForExitAsync(timeout.Token); }
                catch (OperationCanceledException) { process.Kill(true); throw; }
                var output = (await outputTask).Replace("\r\n", "\n");
                var error = await errorTask;
                var isExpectedError = test.Error.Length == 0 ? error.Length == 0 : error.Contains(test.Error);
                if (process.ExitCode != test.Exit || output != test.Output || !isExpectedError)
                    throw new Exception($"exit={process.ExitCode}, stdout={output}, stderr={error}");
                Console.WriteLine($"PASS {test.Name}");
            }
            catch (Exception error)
            {
                failedCount++;
                Console.Error.WriteLine($"FAIL {test.Name}: {error.Message}");
            }
            finally { File.Delete(scriptPath); }
        }
        return failedCount;
    }
}
