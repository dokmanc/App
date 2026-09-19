using System.Data;
using System.Data.Common;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using Serilog.Context;

namespace App.Infrastructure.Data;

internal sealed class LoggingDbCommand : DbCommand
{
    private static readonly string[] sensitiveNameParts =
    [
        "password", "pwd", "secret", "token", "apikey", "key"
    ];

    private static readonly Regex asyncStateMachineMethod =
        new(@"^<(.+)>d__", RegexOptions.Compiled);

    private readonly DbCommand inner;
    private readonly LoggingDbConnection owner;
    private readonly ILogger logger;

    public LoggingDbCommand(DbCommand inner, LoggingDbConnection owner, ILogger logger)
    {
        this.inner = inner;
        this.owner = owner;
        this.logger = logger;
    }

    [AllowNull]
    public override string CommandText
    {
        get => this.inner.CommandText ?? string.Empty;
        set => this.inner.CommandText = value ?? string.Empty;
    }

    public override int CommandTimeout
    {
        get => this.inner.CommandTimeout;
        set => this.inner.CommandTimeout = value;
    }

    public override CommandType CommandType
    {
        get => this.inner.CommandType;
        set => this.inner.CommandType = value;
    }

    public override bool DesignTimeVisible
    {
        get => this.inner.DesignTimeVisible;
        set => this.inner.DesignTimeVisible = value;
    }

    public override UpdateRowSource UpdatedRowSource
    {
        get => this.inner.UpdatedRowSource;
        set => this.inner.UpdatedRowSource = value;
    }

    protected override DbConnection? DbConnection
    {
        get => this.inner.Connection;
        set => this.inner.Connection = value is LoggingDbConnection logging ? logging.Inner : value;
    }

    protected override DbParameterCollection DbParameterCollection => this.inner.Parameters;

    protected override DbTransaction? DbTransaction
    {
        get => this.inner.Transaction;
        set => this.inner.Transaction = value;
    }

    public override void Cancel() => this.inner.Cancel();

    public override void Prepare() => this.inner.Prepare();

    public override int ExecuteNonQuery() =>
        ExecuteLogged(() => this.inner.ExecuteNonQuery());

    public override object? ExecuteScalar() =>
        ExecuteLogged(() => this.inner.ExecuteScalar());

    protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior) =>
        ExecuteLogged(() => this.inner.ExecuteReader(behavior));

    public override Task<int> ExecuteNonQueryAsync(CancellationToken cancellationToken) =>
        ExecuteLoggedAsync(() => this.inner.ExecuteNonQueryAsync(cancellationToken));

    public override Task<object?> ExecuteScalarAsync(CancellationToken cancellationToken) =>
        ExecuteLoggedAsync(() => this.inner.ExecuteScalarAsync(cancellationToken));

    protected override Task<DbDataReader> ExecuteDbDataReaderAsync(
        CommandBehavior behavior,
        CancellationToken cancellationToken) =>
        ExecuteLoggedAsync(() => this.inner.ExecuteReaderAsync(behavior, cancellationToken));

    protected override DbParameter CreateDbParameter() => this.inner.CreateParameter();

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            this.inner.Dispose();
        }

        base.Dispose(disposing);
    }

    private T ExecuteLogged<T>(Func<T> execute)
    {
        if (!this.logger.IsEnabled(LogLevel.Trace))
        {
            return execute();
        }

        // Capture before the call so the timer starts after we have the frame,
        // and so async continuations cannot change what we attribute the SQL to.
        var caller = CaptureCaller();
        var stopwatch = Stopwatch.StartNew();
        try
        {
            return execute();
        }
        finally
        {
            stopwatch.Stop();
            WriteTraceLog(stopwatch.ElapsedMilliseconds, caller);
        }
    }

    private async Task<T> ExecuteLoggedAsync<T>(Func<Task<T>> execute)
    {
        if (!this.logger.IsEnabled(LogLevel.Trace))
        {
            return await execute();
        }

        var caller = CaptureCaller();
        var stopwatch = Stopwatch.StartNew();

        try
        {
            return await execute();
        }
        finally
        {
            stopwatch.Stop();
            WriteTraceLog(stopwatch.ElapsedMilliseconds, caller);
        }
    }

    private void WriteTraceLog(long elapsedMs, CallerInfo caller)
    {
        double elapsedSeconds = elapsedMs / 1000.00;

        using (LogContext.PushProperty("Sql", CommandText))
        using (LogContext.PushProperty("Parameters", FormatParameters()))
        using (LogContext.PushProperty("ElapsedSeconds", elapsedSeconds))
        using (LogContext.PushProperty("CallerMethod", caller.Method))
        using (LogContext.PushProperty("CallerFile", caller.File))
        using (LogContext.PushProperty("CallerLine", caller.Line))
        {
            this.logger.LogTrace("Executed SQL");
        }
    }

    /// <summary>
    /// Walks past this wrapper, Dapper, the driver, and the BCL until it finds
    /// a frame in an assembly marked with <see cref="SqlCallerAttribute"/>.
    /// </summary>
    private static CallerInfo CaptureCaller()
    {
        var stack = new StackTrace(fNeedFileInfo: true);

        for (var i = 0; i < stack.FrameCount; i++)
        {
            var frame = stack.GetFrame(i);
            var method = frame?.GetMethod();

            if (method is null || IsSkipped(method))
            {
                continue;
            }

            return new CallerInfo(
                GetCallerMethodName(method),
                RelativizeFile(frame!.GetFileName()),
                frame.GetFileLineNumber());
        }

        return CallerInfo.Unknown;
    }

    private static bool IsSkipped(MethodBase method)
    {
        var type = method.DeclaringType;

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

    private static bool IsLoggingInfrastructure(Type type)
    {
        for (var current = type; current is not null; current = current.DeclaringType)
        {
            if (current == typeof(LoggingDbCommand) || current == typeof(LoggingDbConnection))
            {
                return true;
            }
        }

        return false;
    }

    private static string GetCallerMethodName(MethodBase method)
    {
        var methodName = method.Name;

        // Async methods compile to a state machine whose type is <ListAsync>d__12.
        if (methodName is "MoveNext" || methodName.Contains('<') || methodName.Contains('>'))
        {
            var declaringType = method.DeclaringType;

            if (declaringType is not null)
            {
                var match = asyncStateMachineMethod.Match(declaringType.Name);

                if (match.Success)
                {
                    return match.Groups[1].Value;
                }
            }
        }

        return string.IsNullOrEmpty(methodName) ? "Unknown" : methodName;
    }

    /// <summary>
    /// Turns an absolute PDB path into a repo-relative one when it contains src\.
    /// </summary>
    private static string RelativizeFile(string? fullPath)
    {
        if (string.IsNullOrWhiteSpace(fullPath))
        {
            return "Unknown";
        }

        var normalized = fullPath.Replace('/', '\\');
        var marker = "\\src\\";
        var index = normalized.IndexOf(marker, StringComparison.OrdinalIgnoreCase);

        if (index >= 0)
        {
            return normalized[(index + 1)..];
        }

        return normalized;
    }

    private string FormatParameters()
    {
        if (Parameters.Count == 0)
        {
            return string.Empty;
        }

        var parts = new List<string>(Parameters.Count);

        foreach (DbParameter parameter in Parameters)
        {
            var name = string.IsNullOrWhiteSpace(parameter.ParameterName)
                ? "?"
                : parameter.ParameterName;
            parts.Add($"{name}={FormatValue(parameter)}");
        }

        return string.Join(", ", parts);
    }

    private static string FormatValue(IDataParameter parameter)
    {
        if (parameter.Value is null or DBNull)
        {
            return "<null>";
        }

        var name = parameter.ParameterName ?? string.Empty;

        if (sensitiveNameParts.Any(part => name.Contains(part, StringComparison.OrdinalIgnoreCase)))
        {
            return "***";
        }

        return Convert.ToString(parameter.Value, CultureInfo.InvariantCulture) ?? string.Empty;
    }

    private readonly record struct CallerInfo(string Method, string File, int Line)
    {
        public static CallerInfo Unknown { get; } = new("Unknown", "Unknown", 0);
    }
}
