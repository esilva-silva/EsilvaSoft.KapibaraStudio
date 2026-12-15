namespace EsilvaSoft.KapibaraStudio.Autocomplete.Core.Completion;

/// <summary>Rastreador mais identidade já validada: o laço de candidatos só precisa do símbolo.</summary>
internal readonly record struct CompletionRankingUsageScope(CompletionUsageTracker Tracker, CompletionUsageIdentity Identity)
{
    public static CompletionRankingUsageScope? TryCreate(CompletionUsageTracker? tracker, CompletionContext context) =>
        tracker is not null && CompletionUsageIdentity.TryCreate(context) is { } identity ? new(tracker, identity) : null;

    public double UsageOf(string symbolId) => string.IsNullOrWhiteSpace(symbolId)
        ? 0
        : Tracker.GetUsage(Identity.KeyFor(symbolId));
}
