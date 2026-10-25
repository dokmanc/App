using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using App.Application.Logging;

namespace App.Infrastructure.Logging;

/// <summary>
/// Chooses the active log file and rolls to a new file when size constraints require rotation.
/// </summary>
public sealed class LogFileRoller
{
    private readonly string directory;
    private readonly long maxFileBytes;
    private readonly long maxFolderBytes;
    private readonly ILogger logger;
    private readonly object gate = new();
    private string? currentFileName;

    /// <summary>
    /// Initializes a new instance of the <see cref="LogFileRoller"/> class.
    /// </summary>
    /// <param name="directory">Directory path used for file enumeration or writes.</param>
    /// <param name="maxFileKB">The max file kb parameter.</param>
    /// <param name="maxFolderKB">The max folder kb parameter.</param>
    /// <param name="logger">Logger used to emit diagnostic events.</param>
    public LogFileRoller(string directory, long MaxFileKb, long MaxFolderKb, ILogger logger)
    {
        this.directory = directory;
        long fileKB = MaxFileKb > 0 ? MaxFileKb : LogFileOptions.DefaultMaxFileKb;
        this.maxFileBytes = fileKB * 1024;
        long folderKB = MaxFolderKb > 0 ? MaxFolderKb : LogFileOptions.DefaultMaxFolderKb;
        this.maxFolderBytes = folderKB * 1024;
        this.logger = logger ?? NullLogger.Instance;
        this.currentFileName = FindResumableFileName();
    }

    /// <summary>
    /// Resolves the log file name for the given local event time, creating a new file if necessary.
    /// </summary>
    /// <param name="eventLocal">The event local parameter.</param>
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

    /// <summary>
    /// Finds the most recent log file that can be resumed/is under the maximum file size. Returns null if none is
    /// found.
    /// </summary>
    /// <returns>The name of the resumable log file, or null if none is found.</returns>
    private string? FindResumableFileName()
    {
        if (!Directory.Exists(this.directory))
        {
            return null;
        }

        LogFileStamp? newest = null;

        foreach (string path in Directory.EnumerateFiles(this.directory, "*" + LogFileNames.LogFileSuffix))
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

    /// <summary>
    /// Creates a new log file name for the given local event time. If a file with the same timestamp already exists, it
    /// will increment the sequence number until it finds a name that is under the maximum file size.
    /// </summary>
    /// <param name="eventLocal">The event local parameter.</param>
    /// <returns>The name of the new log file.</returns>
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
            string name = LogFileNames.Create(created, sequence);

            if (GetFileByteLength(name) < this.maxFileBytes)
            {
                return name;
            }

            sequence++;
        }
    }

    /// <summary>
    /// Retrieves file byte length for the current request context.
    /// </summary>
    /// <param name="fileName">Name of the file to read, filter, or export.</param>
    /// <returns>The byte length of the file, or 0 if the file does not exist or cannot be accessed.</returns>
    private long GetFileByteLength(string fileName)
    {
        string? path = Path.Combine(this.directory, fileName);

        try
        {
            FileInfo info = new(path);
            return info.Exists ? info.Length : 0;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return 0;
        }
    }
}
