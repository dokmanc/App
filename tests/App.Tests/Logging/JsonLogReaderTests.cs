using System.Text;
using App.Application.Logging;
using App.Infrastructure.Logging;
using Serilog.Events;
using Serilog.Formatting.Json;
using Serilog.Parsing;

namespace App.Tests.Logging;

/// <summary>
/// Tests json log reader behavior.
/// </summary>
public class JsonLogReaderTests
{
    /// <summary>
    /// Verifies <c>ReadAsyncMapsJsonFormatterOutput</c> behavior.
    /// </summary>
    /// <returns>A task that completes when the operation finishes.</returns>
    [Fact]
    public async Task ReadAsyncMapsJsonFormatterOutput()
    {
        string directory = Path.Combine(Path.GetTempPath(), "app-json-logs-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);

        try
        {
            DateTimeOffset timestamp = new(2026, 10, 17, 11, 13, 0, TimeSpan.FromHours(-4));
            const string sql = "select \"id\"\r\nfrom t";
            InvalidOperationException exception = new("bad \"thing\"");

            LogEvent logEvent = new(
                timestamp,
                LogEventLevel.Error,
                exception,
                new MessageTemplateParser().Parse("Executed {Sql}"),
                [
                    new LogEventProperty("Database", new ScalarValue("Fds")),
                    new LogEventProperty("Sql", new ScalarValue(sql)),
                    new LogEventProperty("ElapsedSeconds", new ScalarValue(1.5d)),
                    new LogEventProperty("CallerLine", new ScalarValue(42)),
                    new LogEventProperty("CallerMethod", new ScalarValue("ListAsync")),
                    new LogEventProperty("CallerFile", new ScalarValue("src/App.Infrastructure/Data/RateRepository.cs")),
                    new LogEventProperty("SourceContext", new ScalarValue("RateRepository")),
                    new LogEventProperty("RequestId", new ScalarValue("req-1")),
                    new LogEventProperty("SessionId", new ScalarValue("sess-1")),
                    new LogEventProperty("ConnectionId", new ScalarValue("conn-1")),
                    new LogEventProperty("TraceId", new ScalarValue("trace-1")),
                    new LogEventProperty("SpanId", new ScalarValue("span-1")),
                    new LogEventProperty("ActionId", new ScalarValue("action-1")),
                    new LogEventProperty("ActionName", new ScalarValue("Rates/Index")),
                    new LogEventProperty("RequestPath", new ScalarValue("/Rates")),
                    new LogEventProperty("Commit", new ScalarValue("abc123")),
                    new LogEventProperty("Parameters", new ScalarValue(null)),
                    new LogEventProperty("ParentId", new ScalarValue("parent-1")),
                    new LogEventProperty("Extra", new ScalarValue("kept-in-file")),
                    new LogEventProperty("State", new ScalarValue("Executed {Sql}")),
                ]);

            StringWriter buffer = new();
            new JsonFormatter(renderMessage: true).Format(logEvent, buffer);
            string formatted = buffer.ToString();

            string fileName = LogFileNames.Create(new DateTime(2026, 10, 17, 11, 13, 45, DateTimeKind.Local));

            await File.WriteAllTextAsync(
                Path.Combine(directory, fileName),
                formatted + "not-json" + Environment.NewLine + Environment.NewLine,
                Encoding.UTF8);

            Assert.Contains("\"Extra\":\"kept-in-file\"", formatted, StringComparison.Ordinal);

            JsonLogReader reader = new(new LogFileOptionsStub(new LogFileOptions { Directory = directory }));
            IReadOnlyList<LogEntryDto> entries = await reader.ReadAsync(fileName);

            LogEntryDto entry = Assert.Single(entries);
            Assert.Equal(timestamp, entry.Timestamp);
            Assert.Equal(LogSeverity.Error, entry.Level);
            Assert.Equal(logEvent.MessageTemplate.Render(logEvent.Properties), entry.Message);
            Assert.Equal(exception.ToString(), entry.Exception);
            Assert.Equal("RateRepository", entry.SourceContext);
            Assert.NotNull(entry.Sql);
            Assert.Equal("Fds", entry.Sql.Database);
            Assert.Equal(sql, entry.Sql.Text);
            Assert.False(entry.Extras.ContainsKey("Database"));
            Assert.Equal(1.5d, entry.Sql.ElapsedSeconds);
            Assert.Null(entry.Sql.Parameters);
            Assert.NotNull(entry.Caller);
            Assert.Equal("ListAsync", entry.Caller.Method);
            Assert.Equal("src/App.Infrastructure/Data/RateRepository.cs", entry.Caller.File);
            Assert.Equal(42, entry.Caller.Line);
            Assert.Equal("req-1", entry.Scope.RequestId);
            Assert.Equal("sess-1", entry.Scope.SessionId);
            Assert.Equal("conn-1", entry.Scope.ConnectionId);
            Assert.Equal("trace-1", entry.Scope.TraceId);
            Assert.Equal("span-1", entry.Scope.SpanId);
            Assert.Equal("action-1", entry.Route.ActionId);
            Assert.Equal("Rates/Index", entry.Route.ActionName);
            Assert.Equal("/Rates", entry.Route.RequestPath);
            Assert.Equal("abc123", entry.Commit);
            Assert.Equal("kept-in-file", entry.Extras["Extra"]);
            Assert.Equal("parent-1", entry.Extras["ParentId"]);
            Assert.False(entry.Extras.ContainsKey("MessageTemplate"));
            Assert.False(entry.Extras.ContainsKey("Commit"));
            Assert.False(entry.Extras.ContainsKey("Sql"));
            Assert.False(entry.Extras.ContainsKey("RequestId"));
            Assert.False(entry.Extras.ContainsKey("TraceId"));
            Assert.False(entry.Extras.ContainsKey("State"));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    /// Verifies <c>ReadAsyncReadsRootTraceAndSpan</c> behavior.
    /// </summary>
    /// <returns>A task that completes when the operation finishes.</returns>
    [Fact]
    public async Task ReadAsyncReadsRootTraceAndSpan()
    {
        string directory = Path.Combine(Path.GetTempPath(), "app-json-logs-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);

        try
        {
            const string line = """
                {"Timestamp":"2026-10-17T20:28:58.4876749-04:00","Level":"Debug","MessageTemplate":"{Message}","RenderedMessage":"HealthService initialized.","TraceId":"trace-root","SpanId":"span-root","Properties":{"RequestId":"req-1","SessionId":"sess-1"}}
                """;

            string fileName = LogFileNames.Create(new DateTime(2026, 10, 17, 20, 28, 58, DateTimeKind.Local));
            await File.WriteAllTextAsync(Path.Combine(directory, fileName), line + Environment.NewLine, Encoding.UTF8);

            JsonLogReader reader = new(new LogFileOptionsStub(new LogFileOptions { Directory = directory }));
            LogEntryDto entry = Assert.Single(await reader.ReadAsync(fileName));

            Assert.Equal("trace-root", entry.Scope.TraceId);
            Assert.Equal("span-root", entry.Scope.SpanId);
            Assert.Equal("req-1", entry.Scope.RequestId);
            Assert.False(entry.Extras.ContainsKey("TraceId"));
            Assert.False(entry.Extras.ContainsKey("SpanId"));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
