namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>A field as the schema sources report it: path, main type, observed types with counts and occurrence.</summary>
internal sealed record LocalAgentObservedField(string Path, string Primary, IReadOnlyList<(string Type, long Count)> Types, double Occurrence);
