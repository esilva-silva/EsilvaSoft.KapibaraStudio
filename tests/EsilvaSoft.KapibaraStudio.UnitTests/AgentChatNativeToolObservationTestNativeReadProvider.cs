using System.Runtime.CompilerServices;
using Avalonia.Headless;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class AgentChatNativeToolObservationTestNativeReadProvider(
    Func<AgentTurnRequest, IAsyncEnumerable<AgentProviderEvent>> script,
    AgentTurnCancellationReport report = AgentTurnCancellationReport.NotReported) : IAgentProvider
{
    private volatile bool _started;

    public string ProviderId => "native";

    public bool Started => _started;

    private AgentTurnCancellationReport Report => report;

    private Func<AgentTurnRequest, IAsyncEnumerable<AgentProviderEvent>> Script => script;

    private void MarkStarted() => _started = true;

    public Task<IAgentSession> CreateSessionAsync(AgentSessionOptions options, CancellationToken cancellationToken) =>
        Task.FromResult<IAgentSession>(new AgentChatNativeToolObservationTestNativeReadProviderSession(Script, Report, MarkStarted));
}
