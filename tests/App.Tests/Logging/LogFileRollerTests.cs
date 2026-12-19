using App.Infrastructure.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace App.Tests.Logging;

/// <summary>
/// Tests log file roller behavior.
/// </summary>
public class LogFileRollerTests
{
    /// <summary>
    /// Verifies that resumes newest file that is still under budget.
    /// </summary>
    [Fact]
    public void ResolveKey_ResumesNewestFileThatIsStillUnderBudget()
    {
        string directory = Path.Combine(Path.GetTempPath(), "log-roller-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);

        try
        {
            DateTime local = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Local);
            string previous = Application.Logging.LogFileNames.Create(local.AddMinutes(-5));
            string latest = Application.Logging.LogFileNames.Create(local.AddMinutes(-1));

            File.WriteAllText(Path.Combine(directory, previous), new string('a', 100));
            File.WriteAllText(Path.Combine(directory, latest), new string('b', 100));

            LogFileRoller roller = new(directory, maxFileKb: 1, maxFolderKb: 20, NullLogger.Instance);

            string resolved = roller.ResolveKey(local);

            Assert.Equal(latest, resolved);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    /// Verifies that <c>ResolveKey</c> creates a new sequence when current file is over budget.
    /// </summary>
    [Fact]
    public void ResolveKey_CreatesANewSequenceWhenCurrentFileIsOverBudget()
    {
        string directory = Path.Combine(Path.GetTempPath(), "log-roller-roll-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);

        try
        {
            DateTime local = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Local);
            string current = Application.Logging.LogFileNames.Create(local);
            File.WriteAllText(Path.Combine(directory, current), new string('x', 2048));

            LogFileRoller roller = new(directory, maxFileKb: 1, maxFolderKb: 10, NullLogger.Instance);

            string resolved = roller.ResolveKey(local);

            Assert.NotEqual(current, resolved);
            Assert.StartsWith("20260101-1200-", resolved, StringComparison.Ordinal);
            Assert.EndsWith(".log.json", resolved, StringComparison.Ordinal);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
