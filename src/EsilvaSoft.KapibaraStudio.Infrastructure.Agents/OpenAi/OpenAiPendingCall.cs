using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.OpenAi;

internal sealed record OpenAiPendingCall(string NativeId)
{
    public TaskCompletionSource<AgentToolResult> Completion { get; } =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
}
