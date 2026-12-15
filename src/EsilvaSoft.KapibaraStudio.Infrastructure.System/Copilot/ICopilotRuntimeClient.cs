using GitHub.Copilot;
using GitHub.Copilot.Rpc;

namespace EsilvaSoft.KapibaraStudio.SystemAdapters.Copilot;


internal interface ICopilotRuntimeClient : IAsyncDisposable
{
    Task StartAsync(CancellationToken token);
    Task<CopilotRuntimeAuthentication> GetAuthStatusAsync(CancellationToken token);
    Task<IReadOnlyList<string>> ListModelIdsAsync(CancellationToken token);
    Task<bool> HasSessionAsync(string id, CancellationToken token);
    Task<ICopilotRuntimeSession> CreateSessionAsync(SessionConfig config, CancellationToken token);
    Task<ICopilotRuntimeSession> ResumeSessionAsync(string id, ResumeSessionConfig config, CancellationToken token);
    Task DeleteSessionAsync(string id, CancellationToken token);
}
