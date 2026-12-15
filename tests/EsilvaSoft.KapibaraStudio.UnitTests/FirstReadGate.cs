using System.Text;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Testing;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class FirstReadGate(MemoryAgentFiles files) : IAgentBoundedFileReader
{
    private int _readCount;
    public TaskCompletionSource FirstReadEntered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public TaskCompletionSource ReleaseFirstRead { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public List<string> Paths { get; } = [];

    public AgentFileReadResult Read(string fullPath, int maximumBytes) => files.Read(fullPath, maximumBytes);

    public async Task<AgentFileReadResult> ReadAsync(string fullPath, int maximumBytes, CancellationToken cancellationToken)
    {
        Paths.Add(fullPath);
        if (Interlocked.Increment(ref _readCount) == 1)
        {
            FirstReadEntered.TrySetResult();
            await ReleaseFirstRead.Task.WaitAsync(cancellationToken);
        }

        return await files.ReadAsync(fullPath, maximumBytes, cancellationToken);
    }
}
