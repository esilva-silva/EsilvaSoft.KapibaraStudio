using System.Collections.Concurrent;
using System.Net;
using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Anthropic;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Tests.Anthropic;


/// <summary>Handler HTTP falso: cada requisição consome a próxima resposta programada. Nenhum socket é aberto.</summary>
internal sealed class FakeClaudeHandler : HttpMessageHandler
{
    private readonly ConcurrentQueue<Func<CancellationToken, HttpResponseMessage>> _responses = new();
    public ConcurrentQueue<CapturedRequest> Requests { get; } = new();
    public TaskCompletionSource RequestCancelled { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public FakeClaudeHandler Enqueue(Func<CancellationToken, HttpResponseMessage> response)
    {
        _responses.Enqueue(response);
        return this;
    }

    public FakeClaudeHandler EnqueueSse(string body, int chunkSize = int.MaxValue, bool hangAtEnd = false) =>
        Enqueue(token => Sse(body, chunkSize, hangAtEnd, token));

    public FakeClaudeHandler EnqueueError(HttpStatusCode status, string type) =>
        Enqueue(_ => new HttpResponseMessage(status)
        {
            Content = new StringContent(JsonSerializer.Serialize(new { type = "error", error = new { type, message = "synthetic" } }),
                Encoding.UTF8, "application/json"),
        });

    /// <summary>Nunca responde: simula servidor sem progresso até o cancelamento.</summary>
    public FakeClaudeHandler EnqueueHang() => Enqueue(_ => throw new InvalidOperationException("unused"));

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var headers = request.Headers.Concat(request.Content?.Headers ?? Enumerable.Empty<KeyValuePair<string, IEnumerable<string>>>())
            .ToDictionary(static header => header.Key.ToLowerInvariant(), static header => string.Join(",", header.Value));
        var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
        Requests.Enqueue(new CapturedRequest(request.Method.Method, request.RequestUri, headers, body));
        if (!_responses.TryDequeue(out var next))
        {
            throw new InvalidOperationException("Nenhuma resposta programada para a requisição.");
        }

        HttpResponseMessage response;
        try
        {
            response = next(cancellationToken);
        }
        catch (InvalidOperationException ex) when (ex.Message == "unused")
        {
            try
            {
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                RequestCancelled.TrySetResult();
                throw;
            }

            throw;
        }

        return response;
    }

    private HttpResponseMessage Sse(string body, int chunkSize, bool hangAtEnd, CancellationToken token) =>
        new(HttpStatusCode.OK)
        {
            Content = new StreamContent(new ChunkedStream(Encoding.UTF8.GetBytes(body), chunkSize, hangAtEnd, RequestCancelled, token))
            {
                Headers = { { "Content-Type", "text/event-stream" } },
            },
        };
}
