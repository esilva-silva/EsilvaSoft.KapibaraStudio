using System.Text.Json.Nodes;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

internal sealed record LocalAgentResultsPage(IReadOnlyList<JsonNode?> Documents, IReadOnlyList<string> Raw, int Sets, bool HasMore, bool Truncated,
    bool SourceCut);
