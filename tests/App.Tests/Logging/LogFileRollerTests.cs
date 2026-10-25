using App.Infrastructure.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace App.Tests.Logging;

public class LogFileRollerTests
{
    [Fact]
    public void ResolveKey_ResumesNewestFileThatIsStillUnderBudget()
    {
        string directory = Path.Combine(Path.GetTempPath(), "log-roller-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);

        try
        {
            DateTime local = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Local);
            string previous = App.Application.Logging.LogFileNames.Create(local.AddMinutes(-5));
            string latest = App.Application.Logging.LogFileNames.Create(local.AddMinutes(-1));

            File.WriteAllText(Path.Combine(directory, previous), new string('a', 100));
            File.WriteAllText(Path.Combine(directory, latest), new string('b', 100));

            LogFileRoller roller = new(directory, MaxFileKb: 1, MaxFolderKb: 20, NullLogger.Instance);

            string resolved = roller.ResolveKey(local);

            Assert.Equal(latest, resolved);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void ResolveKey_CreatesANewSequenceWhenCurrentFileIsOverBudget()
    {
        string directory = Path.Combine(Path.GetTempPath(), "log-roller-roll-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);

        try
        {
            DateTime local = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Local);
            string current = App.Application.Logging.LogFileNames.Create(local);
            File.WriteAllText(Path.Combine(directory, current), new string('x', 2048));

            LogFileRoller roller = new(directory, MaxFileKb: 1, MaxFolderKb: 10, NullLogger.Instance);

            string resolved = roller.ResolveKey(local);

            Assert.NotEqual(current, resolved);
            Assert.True(resolved.StartsWith("20260101-1200-", StringComparison.Ordinal));
            Assert.True(resolved.EndsWith(".log.json", StringComparison.Ordinal));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
