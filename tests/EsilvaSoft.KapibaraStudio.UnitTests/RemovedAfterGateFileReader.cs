using System.Text;
using Avalonia.Headless;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using EsilvaSoft.KapibaraStudio.Testing;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class RemovedAfterGateFileReader(MemoryAgentFiles files) : IAgentBoundedFileReader
{
    public TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public AgentFileReadResult Read(string fullPath, int maximumBytes) => files.Read(fullPath, maximumBytes);

    public async Task<AgentFileReadResult> ReadAsync(string fullPath, int maximumBytes, CancellationToken token)
    {
        Entered.TrySetResult();
        await Release.Task.WaitAsync(token);
        return await files.ReadAsync(fullPath, maximumBytes, token);
    }
}
