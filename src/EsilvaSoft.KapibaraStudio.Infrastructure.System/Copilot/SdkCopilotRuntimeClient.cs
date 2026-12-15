using GitHub.Copilot;
using GitHub.Copilot.Rpc;

namespace EsilvaSoft.KapibaraStudio.SystemAdapters.Copilot;

internal sealed class SdkCopilotRuntimeClient : ICopilotRuntimeClient
{
    private readonly CopilotClient client;
    public SdkCopilotRuntimeClient(CopilotClient client) => this.client = client ?? throw new ArgumentNullException(nameof(client));
    public async Task StartAsync(CancellationToken token) => await client.StartAsync(token).ConfigureAwait(false);
    public async Task<CopilotRuntimeAuthentication> GetAuthStatusAsync(CancellationToken token)
    {
        var status = await client.GetAuthStatusAsync(token).ConfigureAwait(false);
        return new(status.IsAuthenticated, status.AuthType);
    }
    public async Task<IReadOnlyList<string>> ListModelIdsAsync(CancellationToken token) =>
        (await client.ListModelsAsync(token).ConfigureAwait(false)).Select(static model => model.Id).ToArray();
    public async Task<bool> HasSessionAsync(string id, CancellationToken token) =>
        await client.GetSessionMetadataAsync(id, token).ConfigureAwait(false) is not null;
    public async Task<ICopilotRuntimeSession> CreateSessionAsync(SessionConfig config, CancellationToken token) =>
        new SdkSession(await client.CreateSessionAsync(config, token).ConfigureAwait(false));
    public async Task<ICopilotRuntimeSession> ResumeSessionAsync(string id, ResumeSessionConfig config, CancellationToken token) =>
        new SdkSession(await client.ResumeSessionAsync(id, config, token).ConfigureAwait(false));
    public async Task DeleteSessionAsync(string id, CancellationToken token) => await client.DeleteSessionAsync(id, token).ConfigureAwait(false);
    public ValueTask DisposeAsync() => client.DisposeAsync();
}
