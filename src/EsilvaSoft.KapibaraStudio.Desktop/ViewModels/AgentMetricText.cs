using System.Globalization;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

internal static class AgentMetricText
{
    private static LocalizationViewModel Text => LocalizationViewModel.Current;
    public static string Context(AgentContextMeasurement? value, bool sent)
    {
        if (value is null) return Text.Resolve("agentMetricPending");
        var lines = new List<string> { Text.Resolve(sent ? "agentContextSentSnapshot" : "agentContextLocalPreview"),
            Text.Format("agentMetricMeasuredBytes", value.MeasuredBytes),
            Text.Format("agentMetricBytes", Text.Resolve("agentMetricMessage"), value.MessageBytes),
            Text.Format("agentMetricBytes", Text.Resolve("agentMetricInstructions"), value.InstructionsBytes) };
        if (value.AuthorizedContextBytes != 0) lines.Add(Text.Format("agentMetricBytes", Text.Resolve("agentMetricAuthorizedContext"), value.AuthorizedContextBytes));
        foreach (var group in value.Items.GroupBy(static item => item.Kind))
            lines.Add(Text.Format("agentMetricBytes", Text.Resolve(group.Key switch
            { AgentAttachmentKind.ActiveFile => "agentChipActive", AgentAttachmentKind.TabMetadata => "agentMetricMetadata", _ => "agentMetricAttachments" }), group.Sum(static item => item.Bytes)));
        if (value.PendingItems > 0) lines.Add(Text.Format("agentMetricPendingCount", value.PendingItems));
        if (value.FailedItems > 0) lines.Add(Text.Format("agentMetricFailedCount", value.FailedItems));
        lines.Add(Text.Resolve("agentMetricContextLimits"));
        return string.Join('\n', lines);
    }

    public static string Usage(AgentChatConversation conversation, string providerName)
    {
        var lines = new List<string> { Text.Format("agentUsageProvider", providerName), Text.Resolve("agentUsageObservedExecution") };
        var latest = conversation.UsageTurns.LastOrDefault();
        if (latest.Value?.Total is { } total)
        {
            lines.Add(Text.Format("agentUsageTurn", latest.Key.Value));
            lines.Add(Text.Format("agentUsageModel", total.Model ?? Text.Resolve("agentMetricUnavailable")));
            lines.Add(Text.Format("agentUsageInputOutput", Number(total.InputTokens), Number(total.OutputTokens)));
            lines.Add(Text.Format("agentUsageCache", Number(total.CacheReadTokens), Number(total.CacheWriteTokens)));
            if (total.Cost is { } cost) lines.Add(Text.Format("agentUsageCost", cost, total.Currency));
            lines.Add(Text.Format("agentUsageSource", total.Source, latest.Value.UpdatedAtUtc));
            lines.Add(Text.Resolve(latest.Value.IsPartial ? "agentUsagePartial" : "agentUsageTurnComplete"));
        }
        else lines.Add(Text.Resolve("agentMetricUnavailable"));
        try
        {
            lines.Add(Text.Format("agentUsageAccumulated", Number(AgentUsageAccumulator.SumKnown(conversation.UsageTurns.Values.Select(static value => value.Total?.InputTokens))),
                Number(AgentUsageAccumulator.SumKnown(conversation.UsageTurns.Values.Select(static value => value.Total?.OutputTokens)))));
        }
        catch (OverflowException) { lines.Add(Text.Resolve("agentUsageOverflow")); }
        lines.Add(Text.Resolve("agentUsageWindowQuotaUnavailable"));
        return string.Join('\n', lines);
    }
    private static string Number(long? value) => value?.ToString("N0", CultureInfo.CurrentCulture) ?? Text.Resolve("agentMetricUnavailable");
}
