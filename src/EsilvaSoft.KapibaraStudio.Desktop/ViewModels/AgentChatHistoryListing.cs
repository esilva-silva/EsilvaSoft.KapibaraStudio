using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

internal static class AgentChatHistoryListing
{
    internal static IReadOnlyList<AgentHistoryItemViewModel> CreateRows(
        IEnumerable<AgentConversationSummary> summaries, IEnumerable<AgentProviderOption> providers)
    {
        var names = providers.ToDictionary(static provider => provider.ProviderId,
            static provider => provider.Presentation.DisplayName, StringComparer.Ordinal);
        return [.. summaries.Select(summary => new AgentHistoryItemViewModel(summary,
            summary.ProviderId is { } id && names.TryGetValue(id, out var name) ? name : summary.ProviderId))];
    }

    internal static IEnumerable<AgentHistoryItemViewModel> FilterAndGroup(
        IReadOnlyList<AgentHistoryItemViewModel> rows, string term, DateTime today, Func<string, string> resolve)
    {
        string? lastGroup = null;
        foreach (var item in rows.Where(item => term.Length == 0 ||
                     item.DisplayTitle.Contains(term, StringComparison.CurrentCultureIgnoreCase)))
        {
            var date = item.Summary.UpdatedAt?.ToLocalTime().Date;
            item.DateGroup = AgentHistoryDateGroup.Format(date, today, resolve);
            item.ShowsDateGroup = item.DateGroup != lastGroup;
            lastGroup = item.DateGroup;
            yield return item;
        }
    }
}
