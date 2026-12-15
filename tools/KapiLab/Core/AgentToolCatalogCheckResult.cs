namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

public sealed record AgentToolCatalogCheckResult(bool Matches, IReadOnlyList<string> Differences);
