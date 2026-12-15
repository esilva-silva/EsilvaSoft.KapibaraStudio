using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using NUnit.Framework;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Styling;
using Avalonia.Threading;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

internal sealed class PermissionsRepository : IAgentProviderPermissionsRepository
{
    public AgentPersistenceResult<AgentProviderPermissions> LoadResult { get; set; } =
        AgentPersistenceResult.Failure<AgentProviderPermissions>(AgentPersistenceStatus.NotFound);
    public AgentProviderPermissions? Saved { get; private set; }
    public int LoadCalls { get; private set; }

    public Task<AgentPersistenceResult<AgentProviderPermissions>> LoadAsync(string providerId,
        CancellationToken cancellationToken)
    {
        LoadCalls++;
        return Task.FromResult(LoadResult);
    }

    public Task<AgentPersistenceResult<AgentProviderPermissions>> SaveAsync(AgentProviderPermissions permissions,
        long expectedRevision, CancellationToken cancellationToken)
    {
        Saved = permissions with { Revision = expectedRevision + 1 };
        return Task.FromResult(AgentPersistenceResult.Success(Saved));
    }
}
