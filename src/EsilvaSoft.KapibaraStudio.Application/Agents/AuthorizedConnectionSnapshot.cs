namespace EsilvaSoft.KapibaraStudio.Application.Agents;

internal sealed record AuthorizedConnectionSnapshot(Guid SourceGenerationId, string OriginalName, ConnectionSummary Summary);
