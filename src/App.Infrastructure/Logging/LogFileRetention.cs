using App.Application.Logging;
using Microsoft.Extensions.Logging;

namespace App.Infrastructure.Logging;

/// <summary>
/// Enforces total log-folder size limits by deleting oldest parseable log files while preserving the newest file.
/// </summary>
public static class LogFileRetention
{
    /// <summary>
    /// Deletes oldest parseable log files until the folder is at or under
    /// <paramref name="maxFolderBytes"/>. The newest file is never deleted.
    /// Call this once the host is built so the outcome can reach a log file,
    /// and again when a part rolls.
    /// </summary>
    /// <param name="directory">The directory supplied to the operation.</param>
    /// <param name="maxFolderBytes">The max folder bytes supplied to the operation.</param>
    /// <param name="logger">The logger supplied to the operation.</param>
    public static void TrimToBudget(string directory, long maxFolderBytes, ILogger logger)
    {
        if (!Directory.Exists(directory) || maxFolderBytes <= 0)
        {
            return;
        }

        List<LogFileSize> files = CollectLogFiles(directory, logger);

        if (files.Count == 0)
        {
            return;
        }

        files.Sort(CompareOldestFirst);

        long total = files.Sum(file => file.Length);
        (int deleted, int failed) = DeleteOldestFiles(files, total, maxFolderBytes, logger);

        if (deleted > 0 || failed > 0)
        {
            logger.LogInformation(
                "Log retention deleted {DeletedCount} file(s) from {LogDirectory} to fit {MaxFolderBytes} bytes; {FailedCount} could not be deleted.",
                deleted,
                directory,
                maxFolderBytes,
                failed);
        }
    }

    private static List<LogFileSize> CollectLogFiles(string directory, ILogger logger)
    {
        List<LogFileSize> files = new(16);

        foreach (string path in Directory.EnumerateFiles(directory, "*" + LogFileNames.LogFileSuffix))
        {
            string name = Path.GetFileName(path);

            if (!LogFileNames.TryParse(name, out LogFileStamp stamp))
            {
                continue;
            }

            if (!TryGetFileLength(path, name, logger, out long length))
            {
                continue;
            }

            files.Add(new LogFileSize(path, name, length, stamp.CreatedLocal, stamp.Sequence));
        }

        return files;
    }

    private static bool TryGetFileLength(string path, string name, ILogger logger, out long length)
    {
        try
        {
            length = new FileInfo(path).Length;
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            length = 0L;
            logger.LogWarning(ex, "Could not read size of log file {LogFile}.", name);
            return false;
        }
    }

    private static (int Deleted, int Failed) DeleteOldestFiles(
        List<LogFileSize> files,
        long total,
        long maxFolderBytes,
        ILogger logger)
    {
        int deleted = 0;
        int failed = 0;
        string keepName = files[^1].FileName;

        foreach (LogFileSize file in files)
        {
            if (total <= maxFolderBytes)
            {
                break;
            }

            if (file.FileName.Equals(keepName, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            try
            {
                File.Delete(file.Path);
                total -= file.Length;
                deleted++;
                logger.LogInformation("Deleted log file {LogFile} to stay under the folder size cap.", file.FileName);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                failed++;
                logger.LogWarning(ex, "Could not delete log file {LogFile}.", file.FileName);
            }
        }

        return (deleted, failed);
    }

    /// <summary>
    /// Sorts log files by oldest timestamp first, then by sequence number.
    /// </summary>
    /// <param name="left">The left supplied to the operation.</param>
    /// <param name="right">The right supplied to the operation.</param>
    /// <returns>The value produced by the operation.</returns>
    private static int CompareOldestFirst(LogFileSize left, LogFileSize right)
    {
        int created = left.CreatedLocal.CompareTo(right.CreatedLocal);

        if (created != 0)
        {
            return created;
        }

        int sequence = left.Sequence.CompareTo(right.Sequence);

        if (sequence != 0)
        {
            return sequence;
        }

        return string.Compare(left.FileName, right.FileName, StringComparison.OrdinalIgnoreCase);
    }
}
