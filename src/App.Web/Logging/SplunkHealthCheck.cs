using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace App.Web.Logging;

/// <summary>
/// Reads Splunk settings and, when logging is enabled, calls the collector health endpoint.
/// </summary>
public sealed class SplunkHealthCheck : ISplunkHealthCheck
{
    /// <summary>
    /// Name of the HTTP client used for the collector health request.
    /// </summary>
    public const string HttpClientName = "SplunkHealth";

    private const int HealthyCode = 17;
    private const int DisabledCode = 18;

    private readonly SplunkOptions options;
    private readonly HttpClient httpClient;

    /// <summary>
    /// Initializes a new instance of the <see cref="SplunkHealthCheck"/> class.
    /// </summary>
    /// <param name="options">The options supplied to the operation.</param>
    /// <param name="httpClientFactory">The http client factory supplied to the operation.</param>
    public SplunkHealthCheck(IOptions<SplunkOptions> options, IHttpClientFactory httpClientFactory)
        : this(options.Value, httpClientFactory.CreateClient(HttpClientName))
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="SplunkHealthCheck"/> class with an existing client.
    /// </summary>
    /// <param name="options">The options supplied to the operation.</param>
    /// <param name="httpClient">The http client supplied to the operation.</param>
    public SplunkHealthCheck(SplunkOptions options, HttpClient httpClient)
    {
        this.options = options;
        this.httpClient = httpClient;
    }

    /// <inheritdoc />
    public async Task<SplunkHealth> CheckAsync(CancellationToken cancellationToken = default)
    {
        DateTimeOffset checkedAt = DateTimeOffset.Now;

        if (!this.options.Enabled)
        {
            return new SplunkHealth(SplunkHealthStatus.Disabled, checkedAt, "Splunk is turned off in app settings.");
        }

        if (string.IsNullOrWhiteSpace(this.options.HecUrl) || string.IsNullOrWhiteSpace(this.options.Token))
        {
            return new SplunkHealth(
                SplunkHealthStatus.Error,
                checkedAt,
                "Splunk is enabled, but the HEC URL or token is missing.");
        }

        if (!Uri.TryCreate(this.options.HecUrl.Trim(), UriKind.Absolute, out Uri? hecUri)
            || (hecUri.Scheme != Uri.UriSchemeHttp && hecUri.Scheme != Uri.UriSchemeHttps))
        {
            return new SplunkHealth(SplunkHealthStatus.Error, checkedAt, "The HEC URL is not a valid http or https address.");
        }

        string healthUrl = hecUri.GetLeftPart(UriPartial.Authority).TrimEnd('/') + "/services/collector/health";

        try
        {
            using HttpRequestMessage request = new(HttpMethod.Get, healthUrl);
            request.Headers.Authorization = new AuthenticationHeaderValue("Splunk", this.options.Token.Trim());

            using HttpResponseMessage response = await this.httpClient.SendAsync(request, cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);
            return Interpret(response.StatusCode, body, checkedAt);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new SplunkHealth(SplunkHealthStatus.Error, checkedAt, "The Splunk health check timed out.");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            return new SplunkHealth(SplunkHealthStatus.Error, checkedAt, ex.Message);
        }
    }

    /// <summary>
    /// Maps a collector health response to working, disabled, or error.
    /// </summary>
    /// <returns>The result of nterpret.</returns>
    /// <param name="statusCode">The status code supplied to the operation.</param>
    /// <param name="body">The body supplied to the operation.</param>
    /// <param name="checkedAt">The checked at supplied to the operation.</param>
    internal static SplunkHealth Interpret(HttpStatusCode statusCode, string body, DateTimeOffset checkedAt)
    {
        if (TryReadHec(body, out int code, out string text))
        {
            if (code == HealthyCode)
            {
                return new SplunkHealth(SplunkHealthStatus.Working, checkedAt, text);
            }

            if (code == DisabledCode)
            {
                return new SplunkHealth(SplunkHealthStatus.Disabled, checkedAt, text);
            }

            return new SplunkHealth(SplunkHealthStatus.Error, checkedAt, text);
        }

        if (statusCode == HttpStatusCode.OK)
        {
            return new SplunkHealth(SplunkHealthStatus.Working, checkedAt, "HEC is healthy.");
        }

        return new SplunkHealth(SplunkHealthStatus.Error, checkedAt, $"HEC returned HTTP {(int)statusCode}.");
    }

    /// <summary>
    /// Reads the <c>code</c> and <c>text</c> fields from a collector health body.
    /// </summary>
    private static bool TryReadHec(string body, out int code, out string text)
    {
        code = 0;
        text = "";

        if (string.IsNullOrWhiteSpace(body))
        {
            return false;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(body);
            JsonElement root = document.RootElement;

            if (!root.TryGetProperty("code", out JsonElement codeElement) || !TryReadCode(codeElement, out code))
            {
                return false;
            }

            if (root.TryGetProperty("text", out JsonElement textElement)
                && textElement.ValueKind == JsonValueKind.String
                && textElement.GetString() is { } value
                && !string.IsNullOrWhiteSpace(value))
            {
                text = value.Trim();
            }
            else
            {
                text = $"HEC returned code {code}.";
            }

            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    /// <summary>
    /// Reads a collector code stored as a number or a numeric string.
    /// </summary>
    private static bool TryReadCode(JsonElement element, out int code)
    {
        if (element.ValueKind == JsonValueKind.Number && element.TryGetInt32(out code))
        {
            return true;
        }

        if (element.ValueKind == JsonValueKind.String
            && int.TryParse(element.GetString(), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out code))
        {
            return true;
        }

        code = 0;
        return false;
    }
}
