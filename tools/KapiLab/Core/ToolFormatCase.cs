using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

/// <summary>
/// One dataset example with what an evaluation needs to replay it against a real model: the user message as the Studio
/// receives it, the synthetic captured execution the tools read, the format preference of the example, the v1 tools of its
/// turn plan and, for the kapibara-tools-v2 metadata examples, the synthetic tab and metadata the v1 reads answer from.
/// </summary>
internal sealed record ToolFormatCase(ToolFormatDatasetRecord Record, string UserMessage, AgentQueryExecutionSnapshot? Execution,
    AgentToolResultFormat Preference)
{
    public IReadOnlyList<string> PlanTools { get; init; } = ToolFormatDataset.QueryPlan;

    public ToolFormatMetadata? Metadata { get; init; }
}
