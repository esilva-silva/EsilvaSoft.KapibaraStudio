using EsilvaSoft.KapibaraStudio.Application.Agents.Editing;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

internal sealed class AgentProposalModeSnapshotTestBuffer : IAgentBufferEditor
{
    public string Text { get; private set; } = AgentProposalModeSnapshotTestBufferHost.Original;
    public int EditGroups { get; private set; }
    public bool TryApply(IReadOnlyList<LineDiffTextEdit> edits)
    {
        foreach (var edit in edits) Text = Text.Remove(edit.Offset, edit.Length).Insert(edit.Offset, edit.Replacement);
        EditGroups++;
        return true;
    }
}
