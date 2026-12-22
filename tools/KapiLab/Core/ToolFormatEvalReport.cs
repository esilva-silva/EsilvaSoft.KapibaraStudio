namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

internal sealed record ToolFormatEvalReport(string Schema, string Package, string Model, string Contract, string Profile, string? Provider,
    string? Backend, string Thinking, int? Seed, string DomainSha256, ToolFormatEvalSummary Summary,
    IReadOnlyList<ToolFormatEvalCaseResult> Cases, string IdeCommit, string GenAi);
