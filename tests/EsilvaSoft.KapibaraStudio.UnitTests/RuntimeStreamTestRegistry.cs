using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using NUnit.Framework;
using static EsilvaSoft.KapibaraStudio.UnitTests.RuntimeStreamTestSupport;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class RuntimeStreamTestRegistry : IAgentToolRegistry
{
    public const string Payload = "{\"connections\":[]}";
    private static readonly AgentToolDescriptor Descriptor = new(ToolName, 1, AgentToolRisk.ReadOnly, [AgentPermission.ReadMetadata]);
    private readonly ConcurrentQueue<RuntimeStreamTestRegistryCall> _calls = new();
    private int _completed;

    public bool HonorCancellation { get; init; }

    public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public IReadOnlyList<RuntimeStreamTestRegistryCall> Calls => [.. _calls];

    public int CompletedCount => Volatile.Read(ref _completed);

    public IReadOnlyList<AgentToolDescriptor> GetDescriptors() => [Descriptor];

    public AgentToolDescriptor? FindDescriptor(string? name) => name == ToolName ? Descriptor : null;

    public string? GetInputSchemaJson(string? name) => null;

    public string? GetOutputSchemaJson(string? name) => null;

    public async Task<AgentToolInvocationResult> InvokeAsync(AgentPrincipal? principal, AgentInvocationContext? invocationContext,
        AgentOutputDestination? destination, AgentOutputDataScope? outputDataScope, string? name, string? argumentsJson,
        CancellationToken cancellationToken = default)
    {
        _calls.Enqueue(new RuntimeStreamTestRegistryCall(principal!, invocationContext!, destination!, argumentsJson));
        try
        {
            await (HonorCancellation ? Release.Task.WaitAsync(cancellationToken) : Release.Task);
            return AgentToolInvocationResult.Success(Payload);
        }
        finally
        {
            Interlocked.Increment(ref _completed);
        }
    }
}
