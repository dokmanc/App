using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using App.Application.Logging;

namespace App.Infrastructure.Logging;

public sealed class LogFileRoller
{
    private readonly string directory;
    private readonly long maxFileBytes;
    private readonly long maxFolderBytes;
    private readonly ILogger logger;
    private readonly object gate = new();
    private string? currentFileName;

    public LogFileRoller(string directory, long maxFileKB, long maxFolderKB, ILogger? logger = null)
    {
        this.directory = directory;
        long fileKB = maxFileKB > 0 ? maxFileKB : LogFileOptions.DefaultMaxFileKB;
        this.maxFileBytes = fileKB * 1024;
        long folderKB = maxFolderKB > 0 ? maxFolderKB : LogFileOptions.DefaultMaxFolderKB;
        this.maxFolderBytes = folderKB * 1024;
        this.logger = logger ?? NullLogger.Instance;
        this.currentFileName = FindResumableFileName();
    }

    /// <summary>
    /// Resolves the log file name for the given local event time, creating a new file if necessary.
    /// </summary>
    /// <param name="eventLocal">The local time of the event.</param>
    /// <returns>The resolved log file name.</returns>
    /// <exception cref="ArgumentException">Thrown if the provided DateTime is not local.</exception>
    public string ResolveKey(DateTime eventLocal)
    {
        if (eventLocal.Kind != DateTimeKind.Local)
        {
            throw new ArgumentException("Parameter must be a local time.", nameof(eventLocal));
        }

        lock (this.gate)
        {
            if (this.currentFileName is not null &&
                GetFileByteLength(this.currentFileName) < this.maxFileBytes)
            {
                return this.currentFileName;
            }

            this.currentFileName = CreateNewFileName(eventLocal);
            LogFileRetention.TrimToBudget(this.directory, this.maxFolderBytes, this.logger);
            return this.currentFileName;
        }
    }

    private string? FindResumableFileName()
    {
        if (!Directory.Exists(this.directory))
        {
            return null;
        }

        LogFileStamp? newest = null;

        foreach (string path in Directory.EnumerateFiles(this.directory, "*.csv"))
        {
            string? fileName = Path.GetFileName(path);

            if (!LogFileNames.TryParse(fileName, out LogFileStamp stamp))
            {
                continue;
            }

            if (newest is null ||
                stamp.CreatedLocal > newest.CreatedLocal ||
                (stamp.CreatedLocal == newest.CreatedLocal && stamp.Sequence > newest.Sequence))
            {
                newest = stamp;
            }
        }

        if (newest is null || GetFileByteLength(newest.FileName) >= this.maxFileBytes)
        {
            return null;
        }

        return newest.FileName;
    }

    private string CreateNewFileName(DateTime eventLocal)
    {
        DateTime created = new DateTime(
            eventLocal.Year,
            eventLocal.Month,
            eventLocal.Day,
            eventLocal.Hour,
            eventLocal.Minute,
            0,
            eventLocal.Kind);
        int sequence = 0;

        while (true)
        {
            var name = LogFileNames.Create(created, sequence);

            if (GetFileByteLength(name) < this.maxFileBytes)
            {
                return name;
            }

            sequence++;
        }
    }

    private long GetFileByteLength(string fileName)
    {
        string? path = Path.Combine(this.directory, fileName);

        try
        {
            var info = new FileInfo(path);
            return info.Exists ? info.Length : 0;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return 0;
        }
    }
}
