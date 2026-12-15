using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;


internal sealed class FakeAgentContextProvider : IAgentContextProvider
{
    public ConcurrentQueue<AgentContextCaptureRequest> Requests { get; } = new();

    /// <summary>When set, capture waits for it; lets tests mutate state while the capture is in flight.</summary>
    public TaskCompletionSource? Gate { get; set; }

    public async Task<AgentContextSnapshot> CaptureAsync(AgentContextCaptureRequest request, CancellationToken cancellationToken)
    {
        Requests.Enqueue(request);
        if (Gate is { } gate)
        {
            await gate.Task.WaitAsync(cancellationToken);
        }

        var context = request.SelectedText is { } selected ? "SELEÇÃO:\n" + selected
            : request.CollectionName is { } collection ? $"namespace {request.DatabaseName}.{collection}" : null;
        return new AgentContextSnapshot(request.TabId, request.DocumentVersion, DateTimeOffset.UnixEpoch, request.ConnectionId,
            request.DatabaseName, request.CollectionName, context);
    }
}
