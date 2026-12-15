using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Copilot;
using EsilvaSoft.KapibaraStudio.SystemAdapters.Copilot;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Tests.Copilot;

internal sealed class CopilotIsolationRuntimeResources : ICopilotRuntimeResources
{
    public MemoryCopilotRuntime Account { get; } = new();
    public MemoryCopilotRuntime Session { get; } = new();
    public MemoryCopilotRuntime Cleanup { get; } = new();
    public MemoryCopilotSessionStorage Volatile { get; } = new(false);
    public MemoryCopilotSessionStorage Persistent { get; } = new(true);
    public ICopilotSessionFsStore VolatileStore => Volatile;
    public ICopilotSessionFsStore PersistentStore => Persistent;
    public int AccountCalls;
    public int SessionCalls;
    public int CleanupCalls;
    public int Disposals;
    public bool LastPersistent;
    public string? LastWorkingDirectory;
    public ICopilotRuntimeClient CreateAccountClient() { AccountCalls++; return Account; }
    public ICopilotRuntimeClient CreateSessionClient(string? workingDirectory, bool persistent)
    {
        SessionCalls++; LastPersistent = persistent; LastWorkingDirectory = workingDirectory; return Session;
    }
    public ICopilotRuntimeClient CreateCleanupClient(bool volatileSession) { CleanupCalls++; return Cleanup; }
    public void Dispose() => Disposals++;
}
