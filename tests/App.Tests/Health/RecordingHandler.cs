using System.Net;

namespace App.Tests.Health;

internal sealed class RecordingHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, HttpResponseMessage> respond;

    public RecordingHandler(Func<HttpRequestMessage, HttpResponseMessage>? respond = null)
    {
        this.respond = respond ?? (_ => new HttpResponseMessage(HttpStatusCode.OK));
    }

    public int Calls { get; private set; }

    public HttpRequestMessage? LastRequest { get; private set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        this.Calls++;
        this.LastRequest = request;
        return Task.FromResult(this.respond(request));
    }
}
