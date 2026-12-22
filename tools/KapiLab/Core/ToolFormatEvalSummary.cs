namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

internal sealed record ToolFormatEvalSummary(int Cases, int Passed, double PassRate, IReadOnlyDictionary<string, ToolFormatEvalGroup> ByFormat,
    IReadOnlyDictionary<string, ToolFormatEvalGroup> ByTask, ToolFormatEvalPairs Pairs, int NextOffered, int NextFollowed,
    int ErrorRecoveriesAttempted, int ErrorRecoveries, int UnknownToolCorrections, int FailedTurns, double MeanToolCalls,
    double MeanReferenceToolCalls, double MeanDurationMs)
{
    /// <summary>Envelope slips normalized in all cases.</summary>
    public int Normalizations { get; init; }

    /// <summary>Invalid calls answered with an example in all cases.</summary>
    public int InvalidFormatCorrections { get; init; }
}
