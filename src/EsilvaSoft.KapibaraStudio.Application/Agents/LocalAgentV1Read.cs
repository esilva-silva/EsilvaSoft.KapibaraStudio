namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>One read of a v1 tool of the turn plan, made on behalf of a v2 call.</summary>
internal sealed record LocalAgentV1Read(string Name, string ArgumentsJson);
