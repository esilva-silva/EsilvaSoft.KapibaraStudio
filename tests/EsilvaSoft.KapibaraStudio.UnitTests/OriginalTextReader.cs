using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Editing;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class OriginalTextReader(string text) : IAgentBoundedFileReader
{
    public AgentFileReadResult Read(string fullPath, int maximumBytes) =>
        new(AgentFileReadState.Read, System.Text.Encoding.UTF8.GetBytes(text));
    public Task<AgentFileReadResult> ReadAsync(string fullPath, int maximumBytes, CancellationToken cancellationToken) =>
        Task.FromResult(Read(fullPath, maximumBytes));
}
