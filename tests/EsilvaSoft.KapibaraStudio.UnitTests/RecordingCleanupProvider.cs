using Avalonia.Headless;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class RecordingCleanupProvider(string providerId) : IAgentProvider, IAgentProviderSessionCleanup
{
    public ScriptedAgentProvider? SessionProvider { get; init; }
    public string ProviderId { get; } = providerId;
    public bool FailDeletes { get; set; }
    public List<string> DeletedIds { get; } = [];

    public Task<IAgentSession> CreateSessionAsync(AgentSessionOptions options, CancellationToken cancellationToken) =>
        SessionProvider?.CreateSessionAsync(options, cancellationToken) ??
            throw new NotSupportedException("No agent turn is expected in this erase contract test.");

    public Task DeleteProviderSessionAsync(string providerSessionId, CancellationToken cancellationToken)
    {
        DeletedIds.Add(providerSessionId);
        return FailDeletes
            ? Task.FromException(new InvalidOperationException("Synthetic native cleanup failure."))
            : Task.CompletedTask;
    }
}
