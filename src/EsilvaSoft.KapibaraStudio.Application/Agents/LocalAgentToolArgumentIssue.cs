namespace EsilvaSoft.KapibaraStudio.Application.Agents;

internal sealed record LocalAgentToolArgumentIssue(string? Field, string? Expected, IReadOnlyList<string>? Candidates, string Hint);
