using System.ClientModel.Primitives;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.OpenAi;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Tests.OpenAi;

/// <summary>
/// Offline HTTP double. It never delegates to a socket handler, answers only the fixture endpoint and refuses any
/// request beyond the scripted responses (a replay would surface as a failure, not as a silent success).
/// </summary>
internal sealed class OpenAiOfflineHandler : HttpMessageHandler
{
    public static readonly Uri Endpoint = new("https://fixture.invalid/v1/");
    private static readonly Uri Completions = new("https://fixture.invalid/v1/chat/completions");
    private readonly Queue<Func<CancellationToken, Task<HttpResponseMessage>>> _responses = new();
    private readonly object _gate = new();

    public List<string> Requests { get; } = [];
    public List<string> AuthorizationHeaders { get; } = [];
    public TaskCompletionSource RequestStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public OpenAiOfflineHandler Sse(string body)
    {
        _responses.Enqueue(_ => Task.FromResult(Response(HttpStatusCode.OK, body, "text/event-stream")));
        return this;
    }

    public OpenAiOfflineHandler Status(HttpStatusCode status, string errorCode = "fixture_error")
    {
        var body = "{\"error\":{\"message\":\"fixture failure\",\"type\":\"" + errorCode + "\",\"code\":\"" + errorCode + "\"}}";
        _responses.Enqueue(_ => Task.FromResult(Response(status, body, "application/json")));
        return this;
    }

    /// <summary>Accepts the request and then never answers until cancelled.</summary>
    public OpenAiOfflineHandler Hang()
    {
        _responses.Enqueue(async token =>
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, token);
            throw new InvalidOperationException("unreachable");
        });
        return this;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.RequestUri != Completions)
        {
            throw new InvalidOperationException("Destino fora da fixture offline.");
        }

        var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
        Func<CancellationToken, Task<HttpResponseMessage>> next;
        lock (_gate)
        {
            AuthorizationHeaders.Add(request.Headers.Authorization?.ToString() ?? string.Empty);
            Requests.Add(body);
            if (!_responses.TryDequeue(out next!))
            {
                throw new InvalidOperationException("Request inesperado; replay bloqueado pela fixture.");
            }
        }

        RequestStarted.TrySetResult();
        return await next(cancellationToken);
    }

    private static HttpResponseMessage Response(HttpStatusCode status, string body, string mediaType)
    {
        var content = new StreamContent(new FragmentedStream(Encoding.UTF8.GetBytes(body)));
        content.Headers.ContentType = new MediaTypeHeaderValue(mediaType);
        return new HttpResponseMessage(status) { Content = content };
    }
}
