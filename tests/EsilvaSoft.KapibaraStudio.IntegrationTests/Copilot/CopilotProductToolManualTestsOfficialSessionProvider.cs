#pragma warning disable GHCP001
using EsilvaSoft.KapibaraStudio.SystemAdapters.Copilot;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Copilot;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using Avalonia.Headless;
using System.Text.Json;
using GitHub.Copilot;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests.Copilot;

internal sealed class CopilotProductToolManualTestsOfficialSessionProvider(IAgentToolRegistry registry, CopilotVolatileSessionFsStore store)
    : IAgentProvider, IAgentProviderSessionCleanup
{
    private string? _workingDirectory;
    public string ProviderId => CopilotSubscriptionAgentProvider.Id;

    public Task<IAgentSession> CreateSessionAsync(AgentSessionOptions options, CancellationToken cancellationToken)
    {
        _workingDirectory = options.WorkingDirectory;
        var sessionFs = CopilotVolatileSessionFsStore.CreateConfiguration(
            CopilotRuntimeSettings.ResolveWorkingDirectory(options.WorkingDirectory));
        var client = new CopilotClient(CopilotRuntimeSettings.SessionClientOptions(options.WorkingDirectory, sessionFs));
        return Task.FromResult<IAgentSession>(new CopilotSubscriptionAgentSession(registry, options, client, store));
    }

    public async Task DeleteProviderSessionAsync(string providerSessionId, CancellationToken cancellationToken)
    {
        var sessionFs = CopilotVolatileSessionFsStore.CreateConfiguration(_workingDirectory ?? throw new InvalidOperationException("No session created."));
        await using var client = new CopilotClient(CopilotRuntimeSettings.SessionClientOptions(
            _workingDirectory, sessionFs));
        await client.StartAsync(cancellationToken);
        if (await client.GetSessionMetadataAsync(providerSessionId, cancellationToken) is not null)
            await client.DeleteSessionAsync(providerSessionId, cancellationToken);
        await store.DeleteSessionAsync(providerSessionId, cancellationToken);
    }
}
#pragma warning restore GHCP001
