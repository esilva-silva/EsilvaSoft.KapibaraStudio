using EsilvaSoft.KapibaraStudio.SystemAdapters.Copilot;
using GitHub.Copilot;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Tests.Copilot;

internal sealed class MemoryCopilotSubscription(Action dispose) : IDisposable { public void Dispose() => dispose(); }
