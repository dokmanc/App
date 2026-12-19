using Xunit.Runners;

namespace App.Tests;

/// <summary>
/// Represents a program.
/// </summary>
public static class Program
{
    /// <summary>
    /// Runs the application.
    /// </summary>
    /// <param name="args">The args supplied to the operation.</param>
    /// <returns>The result of main.</returns>
    public static int Main(string[] args)
    {
        string assemblyPath = typeof(Program).Assembly.Location;
        using AssemblyRunner runner = AssemblyRunner.WithoutAppDomain(assemblyPath);
        TaskCompletionSource completion = new();
        List<string> passed = [];
        List<string> failed = [];
        object gate = new();

        runner.OnTestPassed = result =>
        {
            lock (gate)
            {
                passed.Add(result.TestDisplayName);
            }
        };

        runner.OnTestFailed = result =>
        {
            lock (gate)
            {
                failed.Add(result.TestDisplayName);
            }

            Console.Error.WriteLine(result.TestDisplayName);
            Console.Error.WriteLine(result.ExceptionMessage);

            if (!string.IsNullOrEmpty(result.ExceptionStackTrace))
            {
                Console.Error.WriteLine(result.ExceptionStackTrace);
            }
        };

        runner.OnExecutionComplete = _ => completion.TrySetResult();

        AssemblyRunnerStartOptions options = new()
        {
            Parallel = false,
            TypesToRun = args,
        };

        runner.Start(options);
        completion.Task.Wait();

        List<string> passedNames;
        List<string> failedNames;

        lock (gate)
        {
            passedNames = [.. passed];
            failedNames = [.. failed];
        }

        WriteResults("Passed", passedNames);
        WriteResults("Failed", failedNames);

        return failedNames.Count == 0 ? 0 : 1;
    }

    private static void WriteResults(string label, List<string> names)
    {
        Console.WriteLine(label + ": " + names.Count);

        foreach (string name in names)
        {
            Console.WriteLine("  " + name);
        }

        Console.WriteLine();
    }
}
