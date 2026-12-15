using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

internal static class WorkspaceTabAgentSnapshots
{
    internal static AgentQueryResultSnapshot[] CaptureResults(AgentQueryOrigin primary, IEnumerable<StructuredResultSet> resultSets)
    {
        return resultSets.Select(set =>
        {
            // A local Console expression inherits the execution's primary context. A known MongoDB result
            // retains its own connection, generation and namespace, including scripts using another connection.
            var origin = set.Origin.ProfileId is { } connectionId
                ? new AgentQueryOrigin(connectionId, set.Origin.Profile?.SourceGenerationId,
                    set.Origin.Database, set.Origin.Collection) : primary;
            return new AgentQueryResultSnapshot(origin,
                set.Documents?.Select(document => document.Json) ?? [set.Json], set.IsTruncated);
        }).ToArray();
    }
}
