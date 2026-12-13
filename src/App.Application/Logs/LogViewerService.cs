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
    /// Retrieves the available log files from the configured log directory.
    /// </summary>
    /// <returns>The value produced by this evaluation.</returns>
    public IReadOnlyList<LogFileDto> ListLogFiles() => this.logReader.ListFiles();

    /// <summary>
    /// Retrieves log entries and applies severity, scope, and text filters.
    /// </summary>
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
                .Where(entry => (int)entry.Level >= minimumRank)
                .ToList();
        }

        if (!string.IsNullOrWhiteSpace(requestId))
        {
            entries = entries
                .Where(entry => string.Equals(entry.Scope.RequestId, requestId, StringComparison.Ordinal))
                .ToList();
        }

        if (!string.IsNullOrWhiteSpace(sessionId))
        {
            entries = entries
                .Where(entry => string.Equals(entry.Scope.SessionId, sessionId, StringComparison.Ordinal))
                .ToList();
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            string term = q.Trim();
            entries = entries
                .Where(entry => Matches(entry, term))
                .ToList();
        }

        foreach (Definition definition in LogPropertyFilters.All)
        {
            if (extraFilters is null ||
                !extraFilters.TryGetValue(definition.QueryName, out string? expected) ||
                string.IsNullOrWhiteSpace(expected))
            {
                continue;
            }

            string match = expected;
            entries = entries
                .Where(entry => string.Equals(LogPropertyFilters.Value(entry, definition), match, StringComparison.Ordinal))
                .ToList();
        }

        if (extraFilters is not null &&
            extraFilters.TryGetValue("property", out string? propertyName) &&
            extraFilters.TryGetValue("propertyValue", out string? propertyValue) &&
            !string.IsNullOrWhiteSpace(propertyName) &&
            !string.IsNullOrWhiteSpace(propertyValue))
        {
            string name = propertyName;
            string expected = propertyValue;
            entries = entries
                .Where(entry =>
                    entry.Extras.TryGetValue(name, out string? actual) &&
                    string.Equals(actual, expected, StringComparison.Ordinal))
                .ToList();
        }

        return entries
            .OrderByDescending(entry => entry.Timestamp)
            .ToList();
    }

    /// <summary>
    /// Evaluates whether an entry contains the requested free-text term.
    /// </summary>
    /// <param name="entry">The entry parameter.</param>
    /// <param name="q">Free-text query term used for message search.</param>
    /// <returns>The value produced by this evaluation.</returns>
    private static bool Matches(LogEntryDto entry, string q) =>
        Contains(entry.Message, q)
        || Contains(entry.Sql?.Text, q)
        || Contains(entry.Sql?.Parameters, q)
        || Contains(entry.Caller?.Method, q)
        || Contains(entry.Caller?.File, q)
        || Contains(entry.Exception, q)
        || Contains(entry.Scope.RequestId, q)
        || Contains(entry.Scope.SessionId, q)
        || Contains(entry.Scope.ConnectionId, q)
        || Contains(entry.Scope.TraceId, q)
        || Contains(entry.Scope.SpanId, q)
        || Contains(entry.Route.ActionId, q)
        || Contains(entry.Route.ActionName, q)
        || Contains(entry.Route.RequestPath, q)
        || Contains(entry.SourceContext, q)
        || Contains(entry.Commit, q)
        || Contains(entry.Caller?.Line?.ToString(CultureInfo.InvariantCulture), q)
        || entry.Extras.Any(pair => Contains(pair.Key, q) || Contains(pair.Value, q));

    /// <summary>
    /// Performs a case-insensitive containment check for a nullable string.
    /// </summary>
    /// <param name="value">Input value to evaluate or transform.</param>
    /// <param name="q">Free-text query term used for message search.</param>
    /// <returns>The value produced by this evaluation.</returns>
    private static bool Contains(string? value, string q) =>
        !string.IsNullOrEmpty(value)
        && value.Contains(q, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Attempts to get minimum rank and reports success without throwing for expected miss paths.
    /// </summary>
    /// <param name="level">Requested severity level filter.</param>
    /// <param name="rank">The rank parameter.</param>
    /// <returns>The value produced by the operation.</returns>
    private static bool TryGetMinimumRank(string? level, out int rank)
    {
        rank = 0;

        if (string.IsNullOrWhiteSpace(level) || level.Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            rank = (int)LogSeverity.Verbose;
            return true;
        }

        rank = GetRank(level);
        return true;
    }

    /// <summary>
    /// Retrieves rank for the current request context.
    /// </summary>
    /// <param name="level">Requested severity level filter.</param>
    /// <returns>The value produced by the operation.</returns>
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
