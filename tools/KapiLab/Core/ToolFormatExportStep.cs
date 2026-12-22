using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

/// <summary>
/// One training sample: the exact prompt of one step of the session and what the model must write there. Only the completion
/// is a target. <c>reasoning</c> is always false: the prompt ends with the closed empty think block.
/// </summary>
internal sealed record ToolFormatExportStep(string Schema, string Id, string Example, int Step, string Split, string Task, string Tool, string Format,
    IReadOnlyList<ToolFormatDatasetMessage> Prompt, IReadOnlyList<ToolFormatDatasetMessage> Completion, JsonElement Tools, bool Reasoning)
{
    /// <summary>Null when the export ran without a tokenizer package.</summary>
    public ToolFormatStepTokens? Tokens { get; init; }
}
