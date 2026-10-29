using Xunit.Runners;

namespace App.Tests;

public static class Program
{
    public static int Main(string[] args)
    {
        string assemblyPath = typeof(Program).Assembly.Location;
        using AssemblyRunner runner = AssemblyRunner.WithoutAppDomain(assemblyPath);
        using ManualResetEventSlim finished = new ManualResetEventSlim(false);
        List<string> passed = new();
        List<string> failed = new();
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

        runner.OnExecutionComplete = _ => finished.Set();

        AssemblyRunnerStartOptions options = new AssemblyRunnerStartOptions
        {
            Parallel = false,
            TypesToRun = args,
        };

        runner.Start(options);
        finished.Wait();

        List<string> passedNames;
        List<string> failedNames;

        lock (gate)
        {
            passedNames = passed.ToList();
            failedNames = failed.ToList();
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
