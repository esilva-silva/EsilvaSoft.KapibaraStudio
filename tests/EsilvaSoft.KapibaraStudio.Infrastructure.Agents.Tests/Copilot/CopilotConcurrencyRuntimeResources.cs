using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Copilot;
using EsilvaSoft.KapibaraStudio.SystemAdapters.Copilot;
using GitHub.Copilot;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Tests.Copilot;

internal sealed class CopilotConcurrencyRuntimeResources : ICopilotRuntimeResources
{
    public AccountClient Account { get; } = new();
    public int AccountCreations;
    public int SessionCreations;
    public ICopilotSessionFsStore VolatileStore { get; } = new MemoryCopilotSessionStorage(false);
    public ICopilotSessionFsStore PersistentStore { get; } = new MemoryCopilotSessionStorage(true);
    public ICopilotRuntimeClient CreateAccountClient() { AccountCreations++; return Account; }
    public ICopilotRuntimeClient CreateSessionClient(string? workingDirectory, bool persistent)
    { SessionCreations++; return new MemoryCopilotRuntime(); }
    public ICopilotRuntimeClient CreateCleanupClient(bool volatileSession) => throw new NotSupportedException();
    public void Dispose() { }
}
