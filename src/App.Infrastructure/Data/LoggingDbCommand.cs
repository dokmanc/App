using System.Data;
using System.Data.Common;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using App.Application.Logging;
using Microsoft.Extensions.Logging;
using Serilog.Context;

namespace App.Infrastructure.Data;

/// <summary>
/// Wraps database commands to enrich command execution with structured timing and parameter-safe SQL logging.
/// </summary>
internal sealed class LoggingDbCommand : DbCommand
{
    // Match async state-machine method names: start at "<", capture the method name,
    // then require ">d__"; for example, "<ExecuteAsync>d__5" captures "ExecuteAsync".
    private static readonly Regex asyncStateMachineMethod =
        new(@"^<(.+)>d__", RegexOptions.Compiled);

    private readonly DbCommand dbCommand;

    private readonly LoggingDbConnection owner;

    private readonly ILogger logger;

    private string? description;

    private HashSet<string>? redacted;

    private CallerInfo? caller;

    /// <summary>
    /// Initializes a new instance of the <see cref="LoggingDbCommand"/> class.
    /// </summary>
    /// <param name="dbCommand">The db command supplied to the operation.</param>
    /// <param name="owner">The owner supplied to the operation.</param>
    /// <param name="logger">The logger supplied to the operation.</param>
    public LoggingDbCommand(DbCommand dbCommand, LoggingDbConnection owner, ILogger logger)
    {
        this.dbCommand = dbCommand;
        this.owner = owner;
        this.logger = logger;
    }

    /// <summary>
    /// Gets or sets the command text.
    /// </summary>
    [AllowNull]
    public override string CommandText
    {
        get => this.dbCommand.CommandText;
        set => this.dbCommand.CommandText = value;
    }

    /// <summary>
    /// Gets or sets the command timeout.
    /// </summary>
    public override int CommandTimeout
    {
        get => this.dbCommand.CommandTimeout;
        set => this.dbCommand.CommandTimeout = value;
    }

    /// <summary>
    /// Gets or sets the command type.
    /// </summary>
    public override CommandType CommandType
    {
        get => this.dbCommand.CommandType;
        set => this.dbCommand.CommandType = value;
    }

    /// <summary>
    /// Gets or sets a value indicating whether design time visible.
    /// </summary>
    public override bool DesignTimeVisible
    {
        get => this.dbCommand.DesignTimeVisible;
        set => this.dbCommand.DesignTimeVisible = value;
    }

    /// <summary>
    /// Gets or sets the updated row source.
    /// </summary>
    public override UpdateRowSource UpdatedRowSource
    {
        get => this.dbCommand.UpdatedRowSource;
        set => this.dbCommand.UpdatedRowSource = value;
    }

    /// <summary>
    /// Gets or sets the db connection.
    /// </summary>
    protected override DbConnection? DbConnection
    {
        get => this.dbCommand.Connection;
        set => this.dbCommand.Connection = value is LoggingDbConnection logging ? logging.DbConnection : value;
    }

    /// <summary>
    /// Gets the db parameter collection used by this component.
    /// </summary>
    protected override DbParameterCollection DbParameterCollection => this.dbCommand.Parameters;

    /// <summary>
    /// Gets or sets the db transaction.
    /// </summary>
    protected override DbTransaction? DbTransaction
    {
        get => this.dbCommand.Transaction;
        set => this.dbCommand.Transaction = value;
    }

    /// <summary>
    /// Cancels the underlying database command.
    /// </summary>
    public override void Cancel() => this.dbCommand.Cancel();

    /// <summary>
    /// Prepares the underlying database command for execution.
    /// </summary>
    public override void Prepare() => this.dbCommand.Prepare();

    /// <summary>
    /// Executes a non-query command and records SQL timing metadata when trace logging is enabled.
    /// </summary>
    /// <returns>The affected-row count returned by the database provider.</returns>
    public override int ExecuteNonQuery() =>
        ExecuteLogged(() => this.dbCommand.ExecuteNonQuery());

    /// <summary>
    /// Executes a scalar command and records SQL timing metadata when trace logging is enabled.
    /// </summary>
    /// <returns>The scalar value returned by the database provider.</returns>
    public override object? ExecuteScalar() =>
        ExecuteLogged(() => this.dbCommand.ExecuteScalar());

    /// <summary>
    /// Executes a non-query command asynchronously and records SQL timing metadata when trace logging is enabled.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>A task that produces the affected-row count.</returns>
    public override Task<int> ExecuteNonQueryAsync(CancellationToken cancellationToken) =>
        ExecuteLoggedAsync(() => this.dbCommand.ExecuteNonQueryAsync(cancellationToken));

    /// <summary>
    /// Executes a scalar command asynchronously and records SQL timing metadata when trace logging is enabled.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>A task that produces the scalar value.</returns>
    public override Task<object?> ExecuteScalarAsync(CancellationToken cancellationToken) =>
        ExecuteLoggedAsync(() => this.dbCommand.ExecuteScalarAsync(cancellationToken));

    /// <summary>
    /// Stores the log message, omitted parameter names, and repository execute line for the next execute on this command.
    /// </summary>
    /// <param name="message">The message supplied to the operation.</param>
    /// <param name="redact">The redact supplied to the operation.</param>
    /// <param name="method">The method supplied to the operation.</param>
    /// <param name="file">The file supplied to the operation.</param>
    /// <param name="line">The line supplied to the operation.</param>
    internal void SetLog(
        string? message,
        IEnumerable<string>? redact,
        string? method,
        string? file,
        int line)
    {
        this.description = string.IsNullOrWhiteSpace(message) ? null : message;
        this.redacted = RedactedNames(redact);

        this.caller = new CallerInfo(
            string.IsNullOrEmpty(method) ? "Unknown" : method,
            CallerFile.Relativize(file),
            line);
    }

    /// <summary>
    /// Clears the log message, omitted parameter names, and execute line stored for this command.
    /// </summary>
    internal void ClearLog()
    {
        this.description = null;
        this.redacted = null;
        this.caller = null;
    }

    /// <summary>
    /// Executes a reader command and records SQL timing metadata when trace logging is enabled.
    /// </summary>
    /// <param name="behavior">Reader behavior flags that control buffering and result semantics.</param>
    /// <returns>An open data reader for consuming command results.</returns>
    protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior) =>
        ExecuteLogged(() => this.dbCommand.ExecuteReader(behavior));

    /// <summary>
    /// Executes a reader command asynchronously and captures SQL timing and caller metadata when enabled.
    /// </summary>
    /// <returns>A task representing the asynchronous operation and its result.</returns>
    /// <param name="behavior">The behavior supplied to the operation.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    protected override Task<DbDataReader> ExecuteDbDataReaderAsync(
        CommandBehavior behavior,
        CancellationToken cancellationToken) =>
        ExecuteLoggedAsync(() => this.dbCommand.ExecuteReaderAsync(behavior, cancellationToken));

    /// <summary>
    /// Creates db parameter after applying validation and normalization rules.
    /// </summary>
    /// <returns>The value produced by this evaluation.</returns>
    protected override DbParameter CreateDbParameter() => this.dbCommand.CreateParameter();

    /// <summary>
    /// Disposes the wrapped resource and releases associated logging state.
    /// </summary>
    /// <param name="disposing">The disposing supplied to the operation.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            this.dbCommand.Dispose();
        }

        base.Dispose(disposing);
    }

    /// <summary>
    /// Walks past the logging wrappers to the repository execute call.
    /// An execute extension records its own call site, so this walk is the fallback.
    /// </summary>
    private static CallerInfo CaptureCaller()
    {
        StackTrace stack = new(fNeedFileInfo: true);

        for (int i = 0; i < stack.FrameCount; i++)
        {
            StackFrame? frame = stack.GetFrame(i);
            MethodBase? method = frame?.GetMethod();

            if (method is null || IsSkipped(method))
            {
                continue;
            }

            return new CallerInfo(
                GetCallerMethodName(method),
                CallerFile.Relativize(frame!.GetFileName()),
                frame.GetFileLineNumber());
        }

        return CallerInfo.Unknown;
    }

    /// <summary>
    /// Evaluates whether skipped.
    /// </summary>
    /// <param name="method">The method supplied to the operation.</param>
    /// <returns>The value produced by the operation.</returns>
    private static bool IsSkipped(MethodBase method)
    {
        Type? type = method.DeclaringType;

        if (type is null)
        {
            return true;
        }

        // Async methods compile to nested state machines
        // (LoggingDbCommand.<ExecuteLoggedAsync>d__N), so walk the declaring
        // chain — a type-equality check on LoggingDbCommand alone misses them.
        // These types live in a [SqlCaller] assembly, so they must be filtered
        // before the attribute check below.
        if (IsLoggingInfrastructure(type))
        {
            return true;
        }

        // Assemblies that own repositories (or other SQL issuers) opt in with
        // [assembly: SqlCaller], so a rename away from "RazorApp.*" is fine.
        return !type.Assembly.IsDefined(typeof(SqlCallerAttribute), inherit: false);
    }

    /// <summary>
    /// Evaluates whether logging infrastructure.
    /// </summary>
    /// <param name="type">The type supplied to the operation.</param>
    /// <returns>The value produced by the operation.</returns>
    private static bool IsLoggingInfrastructure(Type type)
    {
        for (Type? current = type; current is not null; current = current.DeclaringType)
        {
            if (current == typeof(LoggingDbCommand)
                || current == typeof(LoggingDbConnection)
                || current == typeof(CommandExtensions))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Retrieves caller method name for the current request context.
    /// </summary>
    /// <param name="method">The method supplied to the operation.</param>
    /// <returns>The value produced by the operation.</returns>
    private static string GetCallerMethodName(MethodBase method)
    {
        string methodName = method.Name;

        // Async methods compile to a state machine whose type is <ListAsync>d__12.
        if (methodName is "MoveNext" || methodName.Contains('<') || methodName.Contains('>'))
        {
            Type? declaringType = method.DeclaringType;

            if (declaringType is not null)
            {
                Match match = asyncStateMachineMethod.Match(declaringType.Name);

                if (match.Success)
                {
                    return match.Groups[1].Value;
                }
            }
        }

        return string.IsNullOrEmpty(methodName) ? "Unknown" : methodName;
    }

    /// <summary>
    /// Normalizes a parameter name for JSON serialization.
    /// </summary>
    /// <param name="parameterName">The parameter name supplied to the operation.</param>
    /// <returns>The value produced by the operation.</returns>
    private static string JsonName(string? parameterName)
    {
        if (string.IsNullOrWhiteSpace(parameterName))
        {
            return "?";
        }

        return parameterName[0] is ':' or '@'
            ? parameterName[1..]
            : parameterName;
    }

    private static HashSet<string>? RedactedNames(IEnumerable<string>? redact)
    {
        if (redact is null)
        {
            return null;
        }

        HashSet<string> names = new(StringComparer.OrdinalIgnoreCase);

        foreach (string name in redact)
        {
            if (!string.IsNullOrWhiteSpace(name))
            {
                names.Add(ParameterName(name));
            }
        }

        return names;
    }

    private static string ParameterName(string? parameterName)
    {
        if (string.IsNullOrWhiteSpace(parameterName))
        {
            return string.Empty;
        }

        return parameterName[0] is ':' or '@'
            ? parameterName[1..]
            : parameterName;
    }

    /// <summary>
    /// Performs the supplied command delegate and records SQL timing when trace logging is enabled.
    /// </summary>
    /// <typeparam name="T">The result type returned by the delegate.</typeparam>
    /// <param name="execute">The execute supplied to the operation.</param>
    /// <returns>The result of execute logged.</returns>
    private T ExecuteLogged<T>(Func<T> execute)
    {
        if (!this.logger.IsEnabled(LogLevel.Trace))
        {
            return execute();
        }

        // Capture before the call so the timer starts after we have the frame,
        // and so async continuations cannot change what we attribute the SQL to.
        CallerInfo traceCallerInfo = this.caller ?? CaptureCaller();
        Stopwatch stopwatch = Stopwatch.StartNew();

        try
        {
            return execute();
        }
        finally
        {
            stopwatch.Stop();
            WriteTraceLog(stopwatch.ElapsedMilliseconds, traceCallerInfo);
        }
    }

    /// <summary>
    /// Performs the supplied asynchronous command delegate and records SQL timing when trace logging is enabled.
    /// </summary>
    /// <typeparam name="T">The result type returned by the delegate.</typeparam>
    /// <param name="execute">The execute supplied to the operation.</param>
    /// <returns>A task that produces the delegate result.</returns>
    private async Task<T> ExecuteLoggedAsync<T>(Func<Task<T>> execute)
    {
        if (!this.logger.IsEnabled(LogLevel.Trace))
        {
            return await execute();
        }

        CallerInfo traceCallerInfo = this.caller ?? CaptureCaller();
        Stopwatch stopwatch = Stopwatch.StartNew();

        try
        {
            return await execute();
        }
        finally
        {
            stopwatch.Stop();
            WriteTraceLog(stopwatch.ElapsedMilliseconds, traceCallerInfo);
        }
    }

    /// <summary>
    /// Writes structured SQL trace data including elapsed time and caller context.
    /// </summary>
    /// <param name="elapsedMs">The elapsed ms supplied to the operation.</param>
    /// <param name="traceCallerInfo">The caller recorded with this trace entry.</param>
    private void WriteTraceLog(long elapsedMs, CallerInfo traceCallerInfo)
    {
        double elapsedSeconds = elapsedMs / 1000.00;

        using (LogContext.PushProperty("Database", this.owner.StoreName))
        using (LogContext.PushProperty("Sql", this.CommandText))
        using (LogContext.PushProperty("Parameters", FormatParameters()))
        using (LogContext.PushProperty("ElapsedSeconds", elapsedSeconds))
        using (LogContext.PushProperty("CallerMethod", traceCallerInfo.Method))
        using (LogContext.PushProperty("CallerFile", traceCallerInfo.File))
        using (LogContext.PushProperty("CallerLine", traceCallerInfo.Line))
        {
            string effectiveDescription = this.description ?? "Executed SQL";

            this.logger.Log(
                LogLevel.Trace,
                default,
                effectiveDescription,
                null,
                static (state, _) => state);
        }
    }

    /// <summary>
    /// Formats parameters.
    /// </summary>
    /// <returns>The value produced by the operation.</returns>
    private string FormatParameters()
    {
        if (this.Parameters.Count == 0)
        {
            return string.Empty;
        }

        Dictionary<string, object?> map = new(this.Parameters.Count, StringComparer.Ordinal);

        foreach (DbParameter parameter in this.Parameters)
        {
            map[JsonName(parameter.ParameterName)] = JsonValue(parameter);
        }

        return JsonSerializer.Serialize(map);
    }

    /// <summary>
    /// Converts a database parameter value into a JSON-safe representation.
    /// </summary>
    /// <param name="parameter">The parameter supplied to the operation.</param>
    /// <returns>The value produced by the operation.</returns>
    private object? JsonValue(IDataParameter parameter)
    {
        if (parameter.Value is null or DBNull)
        {
            return null;
        }

        if (this.IsRedacted(parameter.ParameterName))
        {
            return "******";
        }

        return parameter.Value switch
        {
            DateOnly date => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),

            DateTime dateTime when parameter.DbType == DbType.Date || dateTime.TimeOfDay == TimeSpan.Zero
                => DateOnly.FromDateTime(dateTime).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),

            DateTime dateTime => dateTime.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture),
            DateTimeOffset offset => offset.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture),

            bool or byte or sbyte or short or ushort or int or uint or long or ulong or float or double or decimal
                => parameter.Value,
            string text => text,
            _ => Convert.ToString(parameter.Value, CultureInfo.InvariantCulture),
        };
    }

    private bool IsRedacted(string? parameterName)
    {
        return this.redacted is not null && this.redacted.Contains(ParameterName(parameterName));
    }
}
