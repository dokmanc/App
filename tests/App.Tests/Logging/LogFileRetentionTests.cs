using App.Application.Logging;
using App.Infrastructure.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace App.Tests.Logging;

/// <summary>
/// Tests log file retention behavior.
/// </summary>
public class LogFileRetentionTests
{
    /// <summary>
    /// Verifies that deletes oldest files until under limit and keeps newest.
    /// </summary>
    [Fact]
    public void TrimToBudget_DeletesOldestFilesUntilUnderLimitAndKeepsNewest()
    {
        string directory = Path.Combine(Path.GetTempPath(), "log-retention-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);

        try
        {
            string oldest = Path.Combine(directory, LogFileNames.Create(new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Local)));
            string middle = Path.Combine(directory, LogFileNames.Create(new DateTime(2026, 1, 1, 12, 5, 0, DateTimeKind.Local), 1));
            string newest = Path.Combine(directory, LogFileNames.Create(new DateTime(2026, 1, 1, 12, 10, 0, DateTimeKind.Local), 2));

            File.WriteAllText(oldest, new string('a', 80));
            File.WriteAllText(middle, new string('b', 80));
            File.WriteAllText(newest, new string('c', 80));

            LogFileRetention.TrimToBudget(directory, 160L, NullLogger.Instance);

            Assert.False(File.Exists(oldest));
            Assert.True(File.Exists(middle));
            Assert.True(File.Exists(newest));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    /// Verifies that <c>TrimToBudget</c> ignores invalid or unparsable files.
    /// </summary>
    [Fact]
    public void TrimToBudget_IgnoresInvalidOrUnparsableFiles()
    {
        string directory = Path.Combine(Path.GetTempPath(), "log-retention-invalid-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);

        try
        {
            string valid = Path.Combine(directory, LogFileNames.Create(new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Local)));
            string invalid = Path.Combine(directory, "notes.txt");

            File.WriteAllText(valid, new string('x', 40));
            File.WriteAllText(invalid, new string('y', 200));

            LogFileRetention.TrimToBudget(directory, 20L, NullLogger.Instance);

            Assert.True(File.Exists(valid));
            Assert.True(File.Exists(invalid));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
