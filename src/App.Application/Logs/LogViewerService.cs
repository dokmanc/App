using System.Globalization;
using App.Application.Abstractions;
using App.Application.Logging;

namespace App.Application.Logs;

/// <summary>
/// Reads application log files and applies user-supplied filters to produce pageable log-view data.
/// </summary>
public sealed class LogViewerService : ILogViewerService
{
    private readonly ILogReader logReader;

    /// <summary>
    /// Initializes a new instance of the <see cref="LogViewerService"/> class.
    /// </summary>
    public LogViewerService(ILogReader logReader)
    {
        this.logReader = logReader;
    }

    /// <summary>
    /// Executes listlogfiles.
    /// </summary>
    /// <returns>The computed result.</returns>
    public IReadOnlyList<LogFileDto> ListLogFiles() => this.logReader.ListFiles();

    /// <summary>     /// Executes get logs async.     /// </summary>
    public async Task<IReadOnlyList<LogEntryDto>> GetLogsAsync(
        string fileName,
        string? level,
        string? requestId = null,
        string? sessionId = null,
        string? q = null,
        IReadOnlyDictionary<string, string>? extraFilters = null,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<LogEntryDto> entries = await this.logReader.ReadAsync(fileName, cancellationToken);

        if (TryGetMinimumRank(level, out int minimumRank))
        {
            entries = entries
                .Where(entry => GetRank(entry.Level) >= minimumRank)
                .ToList();
        }

        if (!string.IsNullOrWhiteSpace(requestId))
        {
            entries = entries
                .Where(entry => string.Equals(entry.RequestId, requestId, StringComparison.Ordinal))
                .ToList();
        }

        if (!string.IsNullOrWhiteSpace(sessionId))
        {
            entries = entries
                .Where(entry => string.Equals(entry.SessionId, sessionId, StringComparison.Ordinal))
                .ToList();
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            string term = q.Trim();
            entries = entries
                .Where(entry => Matches(entry, term))
                .ToList();
        }

        foreach (LogPropertyFilters.Definition definition in LogPropertyFilters.All)
        {
            if (extraFilters is null ||
                !extraFilters.TryGetValue(definition.QueryName, out string? expected) ||
                string.IsNullOrWhiteSpace(expected))
            {
                continue;
            }

            string match = expected;
            entries = entries
                .Where(entry =>
                    entry.Extras.TryGetValue(definition.ExtraKey, out string? actual) &&
                    string.Equals(actual, match, StringComparison.Ordinal))
                .ToList();
        }

        return entries
            .OrderByDescending(entry => entry.Timestamp)
            .ToList();
    }

    /// <summary>
    /// Determines whether matches.
    /// </summary>
    /// <param name="entry">The entry value.</param>
    /// <param name="q">The q value.</param>
    /// <returns>The computed result.</returns>
    private static bool Matches(LogEntryDto entry, string q) =>
        Contains(entry.Message, q)
        || Contains(entry.Sql, q)
        || Contains(entry.Parameters, q)
        || Contains(entry.CallerMethod, q)
        || Contains(entry.CallerFile, q)
        || Contains(entry.Exception, q)
        || Contains(entry.RequestId, q)
        || Contains(entry.SessionId, q)
        || Contains(entry.SourceContext, q)
        || Contains(entry.CallerLine?.ToString(CultureInfo.InvariantCulture), q)
        || entry.Extras.Any(pair => Contains(pair.Key, q) || Contains(pair.Value, q));

    /// <summary>
    /// Determines whether contains.
    /// </summary>
    /// <param name="value">The value value.</param>
    /// <param name="q">The q value.</param>
    /// <returns>The computed result.</returns>
    private static bool Contains(string? value, string q) =>
        !string.IsNullOrEmpty(value)
        && value.Contains(q, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Attempts to get minimum rank.
    /// </summary>
    /// <param name="level">The level value.</param>
    /// <param name="rank">The rank value.</param>
    /// <returns>The operation result.</returns>
    private static bool TryGetMinimumRank(string? level, out int rank)
    {
        rank = 0;

        if (string.IsNullOrWhiteSpace(level) || level.Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        rank = GetRank(level);
        return true;
    }

    /// <summary>
    /// Retrieves rank.
    /// </summary>
    /// <param name="level">The level value.</param>
    /// <returns>The operation result.</returns>
    private static int GetRank(string? level)
    {
        if (Enum.TryParse<LogSeverity>(level, ignoreCase: true, out LogSeverity parsed) &&
            Enum.IsDefined(parsed))
        {
            return (int)parsed;
        }

        return -1;
    }
}
