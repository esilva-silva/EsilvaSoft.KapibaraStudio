using EsilvaSoft.KapibaraStudio.SystemAdapters.Copilot;
using Avalonia.Headless;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Copilot;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class SessionProvider(IAgentToolRegistry registry,
    ICopilotSessionFsStore sessionStore, bool editProposalToolRequest = false) : IAgentProvider
{
    public ProductToolMemoryClient Client { get; } = new(editProposalToolRequest);
    public string ProviderId => CopilotSubscriptionAgentProvider.Id;
    public Task<IAgentSession> CreateSessionAsync(AgentSessionOptions options, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult<IAgentSession>(new CopilotSubscriptionAgentSession(registry, options, Client, sessionStore));
    }
}
