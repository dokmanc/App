using App.Infrastructure.Logging;
using App.Web.Logging;
using App.Web.Pages;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;

namespace App.Tests.Logging;

/// <summary>
/// Tests logs model behavior.
/// </summary>
public class LogsModelTests
{
    /// <summary>
    /// Verifies that <c>OnGetAsync</c> reads multiple extra property filters from the query.
    /// </summary>
    /// <returns>A task that completes when the operation finishes.</returns>
    [Fact]
    public async Task OnGetAsync_ReadsMultipleExtraPropertyFiltersFromTheQuery()
    {
        CapturingLogViewerService service = new();

        LogsModel model = CreateModel(
            service,
            "?logFile=test.log.json&level=Verbose&extra.message=Updating%20the%20rate&extra.timerId=abc12345");

        model.LogFile = "test.log.json";
        model.Level = "Verbose";

        await model.OnGetAsync(CancellationToken.None);

        Assert.NotNull(service.LastExtraFilters);
        Assert.Equal("Updating the rate", service.LastExtraFilters["message"]);
        Assert.Equal("abc12345", service.LastExtraFilters["timerId"]);
        Assert.Equal(2, model.ExtraProperties.Count);
    }

    /// <summary>
    /// Verifies that log route preserves every extra property filter.
    /// </summary>
    /// <returns>A task that completes when the operation finishes.</returns>
    [Fact]
    public async Task OnGetAsync_LogRoutePreservesEveryExtraPropertyFilter()
    {
        CapturingLogViewerService service = new();

        LogsModel model = CreateModel(
            service,
            "?extra.message=Updating%20the%20rate&extra.timerId=abc12345");

        await model.OnGetAsync(CancellationToken.None);

        Dictionary<string, string> route = model.LogRouteWith("requestId", "req-9");

        Assert.Equal("req-9", route["requestId"]);
        Assert.Equal("Updating the rate", route[LogsModel.ExtraPropertyPrefix + "message"]);
        Assert.Equal("abc12345", route[LogsModel.ExtraPropertyPrefix + "timerId"]);

        Dictionary<string, string> addingTrace = model.LogRouteWithProperty("message", "Updating the rate");

        Assert.Equal("Updating the rate", addingTrace[LogsModel.ExtraPropertyPrefix + "message"]);
        Assert.Equal("abc12345", addingTrace[LogsModel.ExtraPropertyPrefix + "timerId"]);
    }

    /// <summary>
    /// Verifies that removing one extra property leaves the other.
    /// </summary>
    /// <returns>A task that completes when the operation finishes.</returns>
    [Fact]
    public async Task OnGetAsync_RemovingOneExtraPropertyLeavesTheOther()
    {
        CapturingLogViewerService service = new();

        LogsModel model = CreateModel(
            service,
            "?extra.message=Updating%20the%20rate&extra.timerId=abc12345");

        await model.OnGetAsync(CancellationToken.None);
        Dictionary<string, string> route = model.LogRouteWith(LogsModel.ExtraPropertyPrefix + "message", null);

        Assert.False(route.ContainsKey(LogsModel.ExtraPropertyPrefix + "message"));
        Assert.Equal("abc12345", route[LogsModel.ExtraPropertyPrefix + "timerId"]);
    }

    private static LogsModel CreateModel(CapturingLogViewerService service, string queryString)
    {
        DefaultHttpContext httpContext = new()
        {
            Request =
            {
                QueryString = new QueryString(queryString),
            },
        };

        PageContext pageContext = new(
            new ActionContext(
                httpContext,
                new RouteData(),
                new PageActionDescriptor()));

        LogsModel model = new(
            service,
            new LogFileOptionsStub(new LogFileOptions
            {
                Directory = "logs",
                MaxFolderKb = 1024,
                MaxFileKb = 1024,
            }),
            Options.Create(new SplunkOptions()))
        {
            PageContext = pageContext,
        };

        return model;
    }
}
