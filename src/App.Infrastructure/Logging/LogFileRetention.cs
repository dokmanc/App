using Microsoft.Extensions.Logging;
using RazorApp.Application.Logging;

namespace RazorApp.Infrastructure.Logging;

public static class LogFileRetention
{
    /// <summary>
    /// Deletes log files whose date is outside the retention window. Call this
    /// once the host is built: before that only the bootstrap console logger
    /// exists, so the outcome would never reach a log file.
    /// </summary>
    public static void DeleteExpired(string directory, int retainedDays, ILogger logger)
    {
        if (!Directory.Exists(directory) || retainedDays <= 0)
        {
            return;
        }

        var cutoff = DateOnly.FromDateTime(DateTime.Today.AddDays(-retainedDays));
        var deleted = 0;
        var failed = 0;

        foreach (var path in Directory.EnumerateFiles(directory, "*.csv"))
        {
            var name = Path.GetFileName(path);

            if (!LogFileNames.TryParse(name, out var date) ||
                date >= cutoff)
            {
                continue;
            }

            try
            {
                File.Delete(path);
                deleted++;
                logger.LogInformation("Deleted expired log file {LogFile}.", name);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                failed++;
                logger.LogWarning(ex, "Could not delete expired log file {LogFile}.", name);
            }
        }

        if (deleted > 0 || failed > 0)
        {
            logger.LogInformation(
                "Log retention deleted {DeletedCount} file(s) older than {Cutoff:yyyy-MM-dd} from {LogDirectory}; {FailedCount} could not be deleted.",
                deleted,
                cutoff,
                directory,
                failed);
        }
    }
}
