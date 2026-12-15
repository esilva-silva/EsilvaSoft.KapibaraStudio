using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using EsilvaSoft.KapibaraStudio.Application.Agents;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.CodexAppServer;

/// <summary>A server notification or server-initiated request. The caller must answer requests with <see cref="CodexAppServerJsonRpcTransport.RespondAsync"/>.</summary>
internal sealed record CodexAppServerInboundMessage(string Method, JsonElement Parameters, JsonElement? Id);
