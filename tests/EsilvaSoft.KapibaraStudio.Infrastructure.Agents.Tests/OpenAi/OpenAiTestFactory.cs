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


internal static class OpenAiTestFactory
{
    public const string Model = "fixture-model";

    public static OpenAiAgentProvider Provider(
        OpenAiOfflineHandler handler, IAgentCredentialProvider? credentials = null, OpenAiAgentProviderOptions? options = null,
        IAgentToolRegistry? tools = null) =>
        Provider(handler, () => options ?? new OpenAiAgentProviderOptions(), credentials, tools);

    public static OpenAiAgentProvider Provider(
        OpenAiOfflineHandler handler, Func<OpenAiAgentProviderOptions> options, IAgentCredentialProvider? credentials = null,
        IAgentToolRegistry? tools = null) =>
        new(credentials ?? FakeCredentialProvider.WithKey(), options, tools,
            OpenAiOfflineHandler.Endpoint, new HttpClientPipelineTransport(new HttpClient(handler)));

    public static AgentTurnRequest Turn(string message = "Quantas coleções existem?", string? context = null) =>
        new(AgentTurnId.New(), message, "tab-1", 1, context);

    public static async Task<List<AgentProviderEvent>> CollectAsync(
        IAsyncEnumerable<AgentProviderEvent> stream, Func<AgentProviderEvent, Task>? onEvent = null,
        CancellationToken cancellationToken = default)
    {
        var events = new List<AgentProviderEvent>();
        await foreach (var item in stream.WithCancellation(cancellationToken))
        {
            events.Add(item);
            if (onEvent is not null)
            {
                await onEvent(item);
            }
        }

        return events;
    }

    public static string Text(IEnumerable<AgentProviderEvent> events) =>
        string.Concat(events.Where(static item => item.Kind == AgentEventKind.MessageDelta).Select(static item => item.Text));
}
