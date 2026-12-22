namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>One problem found in a query: where (UTF-16 offset), what kind, the name it is about and, when one is clear, a fix.</summary>
internal sealed record LocalAgentQueryIssue(int Position, string Kind, string Message, string? Fix = null);
