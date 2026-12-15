using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

internal sealed record ViewMaterializationPreview(
    ConnectionProfile Profile,
    string Database,
    string View,
    string Destination,
    string PipelineJson,
    string ViewDefinitionJson,
    string DestinationDefinitionJson)
{
    public bool Matches(ConnectionProfile? profile, string? database, string? view, string? destination, string pipeline) =>
        ReferenceEquals(Profile, profile)
        && string.Equals(Database, database, StringComparison.Ordinal)
        && string.Equals(View, view, StringComparison.Ordinal)
        && string.Equals(Destination, destination, StringComparison.Ordinal)
        && string.Equals(PipelineJson, pipeline, StringComparison.Ordinal);
}
