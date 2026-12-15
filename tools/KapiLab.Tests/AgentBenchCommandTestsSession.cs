using System.CommandLine;
using System.Runtime.CompilerServices;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.KapiLab.Cli;
using EsilvaSoft.KapibaraStudio.KapiLab.Core;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Tests;

internal sealed class AgentBenchCommandTestsSession(AgentBenchCommandTestsFakeProvider provider) : IAgentSession
{
    public bool SupportsReasoning => true;
    public IReadOnlyCollection<string> ProviderErrorCodes => ["InvalidToolCallFormat"];
    public async IAsyncEnumerable<AgentProviderEvent> RunTurnAsync(AgentTurnRequest request,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        provider.SeenSeeds.Add(request.SamplingSeed);
        foreach (var item in provider.GetSteps(request.SamplingSeed))
        {
            cancellationToken.ThrowIfCancellationRequested();
            await Task.Yield();
            yield return item;
        }
    }
    public Task SubmitApprovalAsync(AgentApprovalDecision decision, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task SubmitToolResultAsync(AgentToolResult result, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task CancelTurnAsync(AgentTurnId turnId, CancellationToken cancellationToken) => Task.CompletedTask;
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
