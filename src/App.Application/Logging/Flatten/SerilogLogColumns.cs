namespace App.Application.Logging.Flatten;

/// <summary>
/// Provides predefined column mappings for flattening Serilog JSON events into user-facing log views and exports.
/// </summary>
public static class SerilogLogColumns
{
    /// <summary>
    /// Gets the page produced by this seriloglogcolumns.
    /// </summary>
    public static JsonFlattenOptions Page { get; } = new()
    {
        ColumnNames = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["RenderedMessage"] = "Message",
            ["Properties.SourceContext"] = "SourceContext",
            ["Properties.Sql"] = "Sql",
            ["Properties.ElapsedSeconds"] = "ElapsedSeconds",
            ["Properties.Parameters"] = "Parameters",
            ["Properties.CallerMethod"] = "CallerMethod",
            ["Properties.CallerFile"] = "CallerFile",
            ["Properties.CallerLine"] = "CallerLine",
            ["Properties.RequestId"] = "RequestId",
            ["Properties.SessionId"] = "SessionId",
            ["Properties.Commit"] = "Commit"
        },
        PreferredColumnOrder =
        [
            "Timestamp",
            "Level",
            "Message",
            "Exception",
            "SourceContext",
            "Sql",
            "ElapsedSeconds",
            "Parameters",
            "CallerMethod",
            "CallerFile",
            "CallerLine",
            "RequestId",
            "SessionId",
            "Commit"
        ]
    };

    /// <summary>
    /// Names already printed on a Logs page row. Other flattened properties are shown as extras.
    /// </summary>
    public static readonly HashSet<string> ShownOnLogsPage = new(StringComparer.Ordinal)
    {
        "Timestamp",
        "Level",
        "Message",
        "Exception",
        "SourceContext",
        "Sql",
        "ElapsedSeconds",
        "Parameters",
        "CallerMethod",
        "CallerFile",
        "CallerLine",
        "RequestId",
        "SessionId"
    };
}
