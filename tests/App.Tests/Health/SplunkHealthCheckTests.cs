using System.Net;
using System.Text;
using App.Web.Logging;

namespace App.Tests.Health;

/// <summary>
/// Tests splunk health check behavior.
/// </summary>
public class SplunkHealthCheckTests
{
    /// <summary>
    /// Verifies <c>CheckAsync</c> behavior when disabled does not call splunk.
    /// </summary>
    /// <returns>A task that completes when the operation finishes.</returns>
    [Fact]
    public async Task CheckAsync_WhenDisabled_DoesNotCallSplunk()
    {
        RecordingHandler handler = new();
        SplunkHealthCheck check = Create(new SplunkOptions { Enabled = false, HecUrl = "https://localhost:8088", Token = "token" }, handler);

        SplunkHealth result = await check.CheckAsync();

        Assert.Equal(SplunkHealthStatus.Disabled, result.Status);
        Assert.Equal("Splunk is turned off in app settings.", result.Message);
        Assert.Equal(0, handler.Calls);
    }

    /// <summary>
    /// Verifies <c>CheckAsync</c> behavior when enabled without credentials returns error.
    /// </summary>
    /// <returns>A task that completes when the operation finishes.</returns>
    [Fact]
    public async Task CheckAsync_WhenEnabledWithoutCredentials_ReturnsError()
    {
        RecordingHandler handler = new();
        SplunkHealthCheck check = Create(new SplunkOptions { Enabled = true }, handler);

        SplunkHealth result = await check.CheckAsync();

        Assert.Equal(SplunkHealthStatus.Error, result.Status);
        Assert.Contains("missing", result.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, handler.Calls);
    }

    /// <summary>
    /// Verifies <c>CheckAsync</c> behavior when collector is healthy returns working.
    /// </summary>
    /// <returns>A task that completes when the operation finishes.</returns>
    [Fact]
    public async Task CheckAsync_WhenCollectorIsHealthy_ReturnsWorking()
    {
        RecordingHandler handler = new(Healthy("{\"text\":\"HEC is healthy\",\"code\":17}"));
        SplunkHealthCheck check = Create(Configured(), handler);

        SplunkHealth result = await check.CheckAsync();

        Assert.Equal(SplunkHealthStatus.Working, result.Status);
        Assert.Equal("HEC is healthy", result.Message);
        Assert.Equal(1, handler.Calls);
        Assert.Equal("https://localhost:8088/services/collector/health", handler.LastRequest?.RequestUri?.AbsoluteUri);
        Assert.Equal("Splunk", handler.LastRequest?.Headers.Authorization?.Scheme);
        Assert.Equal("token", handler.LastRequest?.Headers.Authorization?.Parameter);
    }

    /// <summary>
    /// Verifies <c>CheckAsync</c> behavior when collector is disabled returns disabled.
    /// </summary>
    /// <returns>A task that completes when the operation finishes.</returns>
    [Fact]
    public async Task CheckAsync_WhenCollectorIsDisabled_ReturnsDisabled()
    {
        RecordingHandler handler = new(Json(HttpStatusCode.ServiceUnavailable, "{\"text\":\"HEC is disabled\",\"code\":18}"));
        SplunkHealthCheck check = Create(Configured(), handler);

        SplunkHealth result = await check.CheckAsync();

        Assert.Equal(SplunkHealthStatus.Disabled, result.Status);
        Assert.Equal("HEC is disabled", result.Message);
    }

    /// <summary>
    /// Verifies <c>CheckAsync</c> behavior when collector rejects the token returns error.
    /// </summary>
    /// <returns>A task that completes when the operation finishes.</returns>
    [Fact]
    public async Task CheckAsync_WhenCollectorRejectsTheToken_ReturnsError()
    {
        RecordingHandler handler = new(Json(HttpStatusCode.Forbidden, "{\"text\":\"Invalid token\",\"code\":4}"));
        SplunkHealthCheck check = Create(Configured(), handler);

        SplunkHealth result = await check.CheckAsync();

        Assert.Equal(SplunkHealthStatus.Error, result.Status);
        Assert.Equal("Invalid token", result.Message);
    }

    /// <summary>
    /// Verifies <c>CheckAsync</c> behavior when the host is unreachable returns error.
    /// </summary>
    /// <returns>A task that completes when the operation finishes.</returns>
    [Fact]
    public async Task CheckAsync_WhenTheHostIsUnreachable_ReturnsError()
    {
        RecordingHandler handler = new(new HttpRequestException("No connection could be made."));
        SplunkHealthCheck check = Create(Configured(), handler);

        SplunkHealth result = await check.CheckAsync();

        Assert.Equal(SplunkHealthStatus.Error, result.Status);
        Assert.Contains("No connection", result.Message, StringComparison.Ordinal);
    }

    private static SplunkOptions Configured() => new()
    {
        Enabled = true,
        HecUrl = "https://localhost:8088",
        Token = "token",
    };

    private static SplunkHealthCheck Create(SplunkOptions options, HttpMessageHandler handler) =>
        new(options, new HttpClient(handler));

    private static Func<HttpRequestMessage, HttpResponseMessage> Healthy(string body) =>
        Json(HttpStatusCode.OK, body);

    private static Func<HttpRequestMessage, HttpResponseMessage> Json(HttpStatusCode status, string body) =>
        _ => new HttpResponseMessage(status)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        };
}
