namespace EsilvaSoft.KapibaraStudio.Application.Agents;

public sealed record AgentWorkspaceFileListing(IReadOnlyList<AgentWorkspaceFileEntry> Files, bool Truncated);
