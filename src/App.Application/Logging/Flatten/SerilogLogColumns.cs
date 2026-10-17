namespace App.Application.Logging.Flatten;

public static class SerilogLogColumns
{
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
}
