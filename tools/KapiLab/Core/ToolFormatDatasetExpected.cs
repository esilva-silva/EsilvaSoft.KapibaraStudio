namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

/// <summary>
/// How an evaluator checks the answer: <c>number</c> (pt-BR or invariant decimal), <c>contains</c>, <c>all</c> (every
/// comma-separated token) or <c>any</c> (at least one of them).
/// </summary>
internal sealed record ToolFormatDatasetExpected(string Match, string Value);
