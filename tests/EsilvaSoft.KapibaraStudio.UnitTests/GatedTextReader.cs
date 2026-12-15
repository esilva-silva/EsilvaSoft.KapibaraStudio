using System.Collections.Concurrent;
using System.Text;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Editing;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class GatedTextReader(string text) : IAgentBoundedFileReader, IDisposable
{
    public CountdownEvent Entered { get; } = new(2);
    public ManualResetEventSlim Release { get; } = new();
    public bool GateReads { get; set; }
    public AgentFileReadResult Read(string fullPath, int maximumBytes)
    {
        if (GateReads)
        {
            Entered.Signal();
            if (!Release.Wait(TimeSpan.FromSeconds(5))) throw new TimeoutException("Base read gate was not released.");
        }
        return new(AgentFileReadState.Read, Encoding.UTF8.GetBytes(text));
    }

    public Task<AgentFileReadResult> ReadAsync(string fullPath, int maximumBytes, CancellationToken cancellationToken)
        => throw new NotSupportedException();

    public void Dispose()
    {
        Entered.Dispose();
        Release.Dispose();
    }
}
