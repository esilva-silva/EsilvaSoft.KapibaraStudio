using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

/// <summary>One choice of the local agent tool-result format preference.</summary>
public sealed record ToolResultFormatOption(AgentToolResultFormat Value, string Label)
{
    public override string ToString() => Label;
}
