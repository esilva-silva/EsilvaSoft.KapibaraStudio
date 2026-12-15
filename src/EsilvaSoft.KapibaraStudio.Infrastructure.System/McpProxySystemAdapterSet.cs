using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;

namespace EsilvaSoft.KapibaraStudio.SystemAdapters;

/// <summary>Concrete local adapters composed by the standalone MCP proxy.</summary>
public sealed record McpProxySystemAdapterSet(
    IAgentBrokerLocalTransport Transport,
    IClientTransportCredentialStore Credentials,
    IAgentMcpConsole Console);
