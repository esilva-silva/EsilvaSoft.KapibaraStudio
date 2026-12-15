namespace EsilvaSoft.KapibaraStudio.LocalAi.Core;

/// <summary>Optional contract of a package trained for local agent turns. Metadata alone grants no tools.</summary>
public sealed record LocalModelAgentMetadata(
    string PromptFormat, string ChatTemplateFile, string ToolCallFormat, string ToolSchemaVersion,
    int MaxToolCallsPerTurn, int MaxToolResultBytes, string? ConstrainedDecoding);
