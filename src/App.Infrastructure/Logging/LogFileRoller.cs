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
        var fileKB = maxFileKB > 0 ? maxFileKB : LogFileOptions.DefaultMaxFileKB;
        this.maxFileBytes = fileKB * 1024;
        var folderKB = maxFolderKB > 0 ? maxFolderKB : LogFileOptions.DefaultMaxFolderKB;
        this.maxFolderBytes = folderKB * 1024;
        this.logger = logger ?? NullLogger.Instance;
        this.currentFileName = FindResumableFileName();
    }

    public string ResolveKey(DateTime eventLocal)
    {
        lock (this.gate)
        {
            if (this.currentFileName is not null &&
                GetLength(this.currentFileName) < this.maxFileBytes)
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

        foreach (var path in Directory.EnumerateFiles(this.directory, "*.csv"))
        {
            var fileName = Path.GetFileName(path);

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

        if (newest is null || GetLength(newest.FileName) >= this.maxFileBytes)
        {
            return null;
        }

        return newest.FileName;
    }

    private string CreateNewFileName(DateTime eventLocal)
    {
        var created = new DateTime(
            eventLocal.Year,
            eventLocal.Month,
            eventLocal.Day,
            eventLocal.Hour,
            eventLocal.Minute,
            0,
            eventLocal.Kind);
        var sequence = 0;

        while (true)
        {
            if (sequence > 999)
            {
                created = created.AddMinutes(1);
                sequence = 0;
            }

            var name = LogFileNames.Create(created, sequence);

            if (GetLength(name) < this.maxFileBytes)
            {
                return name;
            }

            sequence++;
        }
    }

    private long GetLength(string fileName)
    {
        var path = Path.Combine(this.directory, fileName);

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
