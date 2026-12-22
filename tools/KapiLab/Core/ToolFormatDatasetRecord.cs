using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

/// <summary>
/// One training/evaluation example of the local-agent-qwen3-v2 tool messages. <see cref="ToolContract"/> says which tool
/// catalog the prompt announces: the query examples use v1 tool names, the metadata examples the kapibara-tools-v2 tools. <see cref="Messages"/> ends with the
/// assistant answer (the target); everything before it is exactly the prompt of the last step the Studio would build, which
/// repeats the user request after the last tool message. The prompt of an intermediate call k is the prefix up to it plus
/// that same user message. <see cref="Format"/>,
/// <see cref="Reason"/>, <see cref="Cut"/> and the byte counts describe the last tool message.
/// </summary>
internal sealed record ToolFormatDatasetRecord(
    string Schema, string Id, string Pair, bool Synthetic, string Contract, string ToolContract, string Profile, string Database, string Collection,
    string Query, string Task, string Tool, int Rows, int VisibleRows, string Format, string Reason, string Variant, bool Cut,
    int ToolBytes, int JsonBytes, int ToolCalls, bool ReasoningEnabled, ToolFormatDatasetExpected Expected, JsonElement Tools,
    IReadOnlyList<ToolFormatDatasetMessage> Messages)
{
    /// <summary><c>train</c> or <c>eval</c>; an <c>eval</c> example is never exported for training.</summary>
    public string Split { get; init; } = ToolFormatDatasetSplit.TrainSplit;

    /// <summary>
    /// The tool messages the session elides from the prompt of the final answer (package 6: only the last two stay whole),
    /// with the text that prompt carries instead. <see cref="Messages"/> keeps every result whole, as each call saw it.
    /// </summary>
    public IReadOnlyList<ToolFormatDatasetElision> Elided => ToolFormatDataset.ElidedAtAnswer(Messages);
}
