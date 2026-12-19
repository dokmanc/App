using System.Net;

namespace App.Tests.Health;

/// <summary>
/// Represents a recording handler.
/// </summary>
internal sealed class RecordingHandler : HttpMessageHandler
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RecordingHandler"/> class.
    /// </summary>
    /// <param name="respond">Delegate that creates a response for a recorded request.</param>
    public RecordingHandler(Func<HttpRequestMessage, HttpResponseMessage>? respond = null)
    {
        this.respond = respond;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="RecordingHandler"/> class.
    /// </summary>
    /// <param name="failure">Exception to throw when the handler is invoked.</param>
    public RecordingHandler(Exception failure)
    {
        this.failure = failure;
    }

    /// <summary>
    /// Gets the calls.
    /// </summary>
    public int Calls { get; private set; }

    /// <summary>
    /// Gets the last request.
    /// </summary>
    public HttpRequestMessage? LastRequest { get; private set; }

    /// <inheritdoc/>
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        this.Calls++;
        this.LastRequest = request;

        if (this.failure is not null)
        {
            return Task.FromException<HttpResponseMessage>(this.failure);
        }

        HttpResponseMessage response = this.respond?.Invoke(request) ?? new HttpResponseMessage(HttpStatusCode.OK);
        return Task.FromResult(response);
    }

    private readonly Func<HttpRequestMessage, HttpResponseMessage>? respond;

    private readonly Exception? failure;
}
