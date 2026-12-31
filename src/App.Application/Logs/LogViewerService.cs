using System.Globalization;
using System.Linq;
using App.Application.Abstractions;
using App.Application.Logging;

namespace App.Application.Logs;

/// <summary>
/// Reads application log files and applies user-supplied filters to produce pageable log-view data.
/// </summary>
public sealed class LogViewerService : ILogViewerService
{
    /// <summary>
    /// Initializes a new instance of the <see cref="LogViewerService"/> class.
    /// </summary>
    /// <param name="logReader">The log reader supplied to the operation.</param>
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
    /// <returns>A task representing the asynchronous operation and its result.</returns>
    /// <param name="fileName">Name of the file to read or process.</param>
    /// <param name="level">The level supplied to the operation.</param>
    /// <param name="requestId">The request id supplied to the operation.</param>
    /// <param name="sessionId">The session id supplied to the operation.</param>
    /// <param name="q">The q supplied to the operation.</param>
    /// <param name="extraFilters">The extra filters supplied to the operation.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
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

        entries = ApplyExtraFilters(entries, extraFilters);

        return entries
            .OrderByDescending(entry => entry.Timestamp)
            .ToList();
    }

    private readonly ILogReader logReader;

    private static IReadOnlyList<LogEntryDto> ApplyExtraFilters(
        IReadOnlyList<LogEntryDto> entries,
        IReadOnlyDictionary<string, string>? extraFilters)
    {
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

        if (extraFilters is not null)
        {
            foreach (KeyValuePair<string, string> filter in extraFilters)
            {
                if (IsNamedFilter(filter.Key) || string.IsNullOrWhiteSpace(filter.Value))
                {
                    continue;
                }

                string name = filter.Key;
                string expected = filter.Value;

                entries = entries
                    .Where(entry =>
                        entry.Extras.TryGetValue(name, out string? actual) &&
                        string.Equals(actual, expected, StringComparison.Ordinal))
                    .ToList();
            }
        }

        return entries;
    }

    /// <summary>
    /// Evaluates whether an entry contains the requested free-text term.
    /// </summary>
    /// <param name="entry">The entry supplied to the operation.</param>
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
    /// Reports whether <paramref name="key"/> is a request-scope or request-route filter.
    /// Those keys are applied on their own and are not Other Properties.
    /// </summary>
    /// <param name="key">
    /// A key from the extra filter dictionary.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when <paramref name="key"/> belongs to <see cref="LogPropertyFilters.All"/>.
    /// </returns>
    private static bool IsNamedFilter(string key) =>
        LogPropertyFilters.All.Any(definition =>
            string.Equals(definition.QueryName, key, StringComparison.Ordinal));

    /// <summary>
    /// Attempts to get minimum rank and reports success without throwing for expected miss paths.
    /// </summary>
    /// <param name="level">Requested severity level filter.</param>
    /// <param name="rank">The rank supplied to the operation.</param>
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
