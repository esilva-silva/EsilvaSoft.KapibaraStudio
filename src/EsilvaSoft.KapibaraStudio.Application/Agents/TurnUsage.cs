namespace EsilvaSoft.KapibaraStudio.Application.Agents;

internal readonly record struct TurnUsage(long Count, DateTimeOffset LastSeenUtc, int? MaximumCalls);
