using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.CodexAppServer;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Codex;


internal interface ICodexAppServerConnection : IAsyncDisposable
{
    IAsyncEnumerable<CodexAppServerInboundMessage> Messages { get; }
    Task<JsonElement> RequestAsync(string method, object? parameters = null, CancellationToken cancellationToken = default);
    Task NotifyAsync(string method, object? parameters = null, CancellationToken cancellationToken = default);
    Task RespondAsync(JsonElement id, object? result, CancellationToken cancellationToken = default);
    Task RespondErrorAsync(JsonElement id, int code, string message, CancellationToken cancellationToken = default);
}
