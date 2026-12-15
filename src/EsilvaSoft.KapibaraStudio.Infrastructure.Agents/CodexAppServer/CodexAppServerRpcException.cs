using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using EsilvaSoft.KapibaraStudio.Application.Agents;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.CodexAppServer;


/// <summary>Only the machine-readable RPC code is exposed; server error text may contain user data.</summary>
internal sealed class CodexAppServerRpcException(int code) : Exception("Codex App Server rejected the request.")
{
    public int Code { get; } = code;
}
