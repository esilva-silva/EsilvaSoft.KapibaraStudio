using System.Collections.Concurrent;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Copilot;
using EsilvaSoft.KapibaraStudio.SystemAdapters.Copilot;
using GitHub.Copilot;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Tests.Copilot;

internal sealed class CopilotLifecycleRuntimeResources : ICopilotRuntimeResources
{
    public ConcurrentQueue<string> Operations { get; } = new();
    public ControlledClient Account { get; }
    public ControlledClient Cleanup { get; }
    public MemoryCopilotSessionStorage Volatile { get; } = new(false);
    public ICopilotSessionFsStore VolatileStore => Volatile;
    public ICopilotSessionFsStore PersistentStore { get; } = new MemoryCopilotSessionStorage(true);
    public int Disposals;
    public int AccountCreations;
    public int SessionCreations;
    public int CleanupCreations;
    public CopilotLifecycleRuntimeResources()
    {
        Account = new ControlledClient("account", Operations);
        Cleanup = new ControlledClient("cleanup", Operations);
    }
    public ICopilotRuntimeClient CreateAccountClient() { AccountCreations++; return Account; }
    public ICopilotRuntimeClient CreateSessionClient(string? workingDirectory, bool persistent)
    { SessionCreations++; return new MemoryCopilotRuntime(); }
    public ICopilotRuntimeClient CreateCleanupClient(bool volatileSession) { CleanupCreations++; return Cleanup; }
    public void Dispose() { Disposals++; Operations.Enqueue("owner-closed"); }
}
