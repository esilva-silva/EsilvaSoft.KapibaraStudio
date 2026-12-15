using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.CodexAppServer;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Codex;


internal sealed class CodexAppServerConnection(CodexAppServerJsonRpcTransport transport) : ICodexAppServerConnection
{
    public IAsyncEnumerable<CodexAppServerInboundMessage> Messages => transport.Messages.ReadAllAsync();
    public Task<JsonElement> RequestAsync(string method, object? parameters = null, CancellationToken cancellationToken = default) => transport.RequestAsync(method, parameters, cancellationToken: cancellationToken);
    public Task NotifyAsync(string method, object? parameters = null, CancellationToken cancellationToken = default) => transport.NotifyAsync(method, parameters, cancellationToken);
    public Task RespondAsync(JsonElement id, object? result, CancellationToken cancellationToken = default) => transport.RespondAsync(id, result, cancellationToken);
    public Task RespondErrorAsync(JsonElement id, int code, string message, CancellationToken cancellationToken = default) => transport.RespondErrorAsync(id, code, message, cancellationToken);
    public ValueTask DisposeAsync() => transport.DisposeAsync();
}
