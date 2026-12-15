using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>
/// Platform facts captured by the caller. <see cref="ProductToolsAvailable"/> is false where the authenticated local
/// MCP channel cannot be established (today: Linux, without a transport proof store).
/// </summary>
public sealed record AgentPlatformFacts(bool HasWorkspaceFolder, bool ProductToolsAvailable, bool NativeToolsAvailable = true);
