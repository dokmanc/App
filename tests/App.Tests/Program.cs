using Xunit.Runners;

namespace App.Tests;

public static class Program
{
    public static int Main(string[] args)
    {
        string assemblyPath = typeof(Program).Assembly.Location;
        using AssemblyRunner runner = AssemblyRunner.WithoutAppDomain(assemblyPath);
        using ManualResetEventSlim finished = new ManualResetEventSlim(false);
        int failed = 0;

        runner.OnTestFailed = result =>
        {
            failed++;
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

        return failed == 0 ? 0 : 1;
    }
}
