using System.Net;

namespace App.Tests.Health;

internal sealed class RecordingHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, HttpResponseMessage>? respond;

    private readonly Exception? failure;

    public RecordingHandler(Func<HttpRequestMessage, HttpResponseMessage>? respond = null)
    {
        this.respond = respond;
    }

    public RecordingHandler(Exception failure)
    {
        this.failure = failure;
    }

    public int Calls { get; private set; }

    public HttpRequestMessage? LastRequest { get; private set; }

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
}
