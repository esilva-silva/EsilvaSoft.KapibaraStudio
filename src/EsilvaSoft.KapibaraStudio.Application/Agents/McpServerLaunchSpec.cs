using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;


/// <summary>
/// Process launch of the STDIO MCP proxy for the adapter's <c>--mcp-config</c>. Every argument is a non-secret
/// identifier: the channel proof stays in the OS store and is read by the proxy itself.
/// </summary>
public sealed record McpServerLaunchSpec(string ServerName, string Command, IReadOnlyList<string> Args)
{
    /// <summary>MCP server name; the CLI prefixes tools as <c>mcp__kapibarastudio__&lt;tool&gt;</c>.</summary>
    public const string DefaultServerName = "kapibarastudio";

    /// <summary>MCP name of a registry tool as the Claude Code CLI reports it.</summary>
    public static string ToolName(string registryToolName) =>
        "mcp__" + DefaultServerName + "__" + (registryToolName ?? throw new ArgumentNullException(nameof(registryToolName)));
}
