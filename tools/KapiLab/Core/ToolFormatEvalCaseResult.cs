namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

/// <summary>Result of one dataset example replayed against a real model.</summary>
internal sealed record ToolFormatEvalCaseResult(string Id, string Pair, string Task, string Variant, string Format, string Preference,
    bool Passed, bool AnswerMatched, string? ErrorCode, string? Rejection, string Answer, ToolFormatDatasetExpected Expected,
    IReadOnlyList<ToolFormatEvalCall> ToolCalls, int UnknownToolCorrections, int ReferenceToolCalls, double DurationMs)
{
    /// <summary>Envelope slips the session normalized (package 6), one per slip.</summary>
    public int Normalizations { get; init; }

    /// <summary>Steps whose call could not be read and got the invalid-call answer with an example.</summary>
    public int InvalidFormatCorrections { get; init; }
}
