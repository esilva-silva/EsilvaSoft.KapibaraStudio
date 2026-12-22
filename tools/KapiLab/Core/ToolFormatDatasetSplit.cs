using static EsilvaSoft.KapibaraStudio.KapiLab.Core.ToolFormatDatasetDomains;
using static EsilvaSoft.KapibaraStudio.KapiLab.Core.ToolFormatDatasetPhrasing;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

/// <summary>
/// The training/evaluation split. The held-out domain is evaluation only; in the catalog domain one pair in five of each
/// task with five pairs or more is held out too, chosen by a hash. Both formats of a pair always stay on the same side.
/// </summary>
internal static class ToolFormatDatasetSplit
{
    internal const string TrainSplit = "train";
    internal const string EvalSplit = "eval";

    /// <summary>One pair in this many is held out of a catalog task.</summary>
    private const int HoldOutEvery = 5;

    internal static void AssignSplits(ToolFormatDatasetContext context, string mainDatabase)
    {
        var heldOut = context.Records.Where(record => record.Database == mainDatabase)
            .GroupBy(record => record.Task, StringComparer.Ordinal)
            .SelectMany(task =>
            {
                var pairs = task.Select(record => record.Pair).Distinct(StringComparer.Ordinal).ToList();
                return pairs.OrderBy(pair => Choose(pair, "split", int.MaxValue)).ThenBy(pair => pair, StringComparer.Ordinal)
                    .Take(pairs.Count / HoldOutEvery);
            }).ToHashSet(StringComparer.Ordinal);
        for (var index = 0; index < context.Records.Count; index++)
        {
            var record = context.Records[index];
            record = record with { Split = record.Database == HeldOutDomain || heldOut.Contains(record.Pair) ? EvalSplit : TrainSplit };
            context.Records[index] = record;
            // Every example adds its record and its case together, so both lists share the index.
            if (context.Cases[index].Record.Id != record.Id) throw new InvalidDataException("Registro e caso fora de ordem: " + record.Id);
            context.Cases[index] = context.Cases[index] with { Record = record };
        }
    }
}
