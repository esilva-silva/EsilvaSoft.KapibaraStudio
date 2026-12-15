using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.Application.SchemaLearning;

/// <summary>Per-document dedup so a path repeated within one document (e.g. inside an array) counts once.</summary>
internal sealed class DocumentState
{
    public HashSet<string> PresentPaths { get; } = new(StringComparer.Ordinal);
    public HashSet<string> TypeContributions { get; } = new(StringComparer.Ordinal);
    public HashSet<string> ArrayPresentPaths { get; } = new(StringComparer.Ordinal);
    public HashSet<string> ArrayElementTypeContributions { get; } = new(StringComparer.Ordinal);
}
