using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;


internal sealed class RecordingCredentialSetup : IAgentApiKeyStore
{
    public int Calls { get; private set; }

    public string? LastKeySeen { get; private set; }

    public char[]? LastBuffer { get; private set; }

    public Exception? Failure { get; set; }

    public AgentCredentialSetupOutcome Outcome { get; set; } = AgentCredentialSetupOutcome.Saved;

    public Task<AgentCredentialSetupOutcome> SaveApiKeyAsync(string providerId, char[] apiKey, CancellationToken cancellationToken)
    {
        Calls++;
        LastKeySeen = new string(apiKey);
        LastBuffer = apiKey;
        return Failure is { } failure ? Task.FromException<AgentCredentialSetupOutcome>(failure) : Task.FromResult(Outcome);
    }

    public Task<AgentCredentialSetupOutcome> RemoveApiKeyAsync(string providerId, CancellationToken cancellationToken)
    {
        Calls++;
        return Task.FromResult(AgentCredentialSetupOutcome.Removed);
    }

    public Task<AgentProviderAuthState> GetApiKeyStateAsync(string providerId, CancellationToken cancellationToken) =>
        Task.FromResult(AgentProviderAuthState.Unknown);
}
