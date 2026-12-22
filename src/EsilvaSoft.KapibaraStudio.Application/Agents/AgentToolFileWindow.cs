namespace EsilvaSoft.KapibaraStudio.Application.Agents;

internal sealed record AgentToolFileWindow(string Path, int StartLine, IReadOnlyList<string> Lines, int TotalLines, bool Active);
