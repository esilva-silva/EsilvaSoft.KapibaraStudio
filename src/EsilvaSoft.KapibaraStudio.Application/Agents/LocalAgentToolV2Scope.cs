using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>
/// What a v2 call may read. The connection is the one of the captured tab and never reaches the model. The tab's database
/// and collection are the implicit scope only when the user sends the tab metadata; otherwise the model names them.
/// </summary>
internal sealed record LocalAgentToolV2Scope(
    Guid? ConnectionId, string? Database, string? Collection, IReadOnlySet<string> PlanTools, bool CanEditBuffer, int MaximumBytes,
    string? Buffer = null)
{
    public static LocalAgentToolV2Scope From(AgentTurnRequest request, IEnumerable<string> planTools, bool canEditBuffer, int maximumBytes)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(planTools);
        var tab = request.WorkspaceContext;
        var tabMetadata = request.Permissions?.DataSending.TabMetadata == true;
        Guid? connection = Guid.TryParse(tab?.ConnectionId, out var id) && id != Guid.Empty ? id : null;
        return new(connection, tabMetadata ? NameOrNull(tab?.DatabaseName) : null, tabMetadata ? NameOrNull(tab?.CollectionName) : null,
            planTools.ToHashSet(StringComparer.Ordinal), canEditBuffer, maximumBytes, canEditBuffer ? tab?.BufferText : null);
    }

    private static string? NameOrNull(string? name) => string.IsNullOrWhiteSpace(name) ? null : name;
}
