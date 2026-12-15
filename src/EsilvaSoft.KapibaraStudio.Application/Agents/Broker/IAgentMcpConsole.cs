namespace EsilvaSoft.KapibaraStudio.Application.Agents.Broker;

/// <summary>Host console effects used by the standalone STDIO MCP proxy.</summary>
public interface IAgentMcpConsole
{
    TextWriter StandardError { get; }
    Stream OpenStandardInput();
    Stream OpenStandardOutput();
    void SuppressStandardTextOutput();
}
