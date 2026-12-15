using EsilvaSoft.KapibaraStudio.Desktop.Agents;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

internal sealed class AgentProposalEditors
{
    private readonly Dictionary<Guid, IAgentBufferEditor> _editors = [];

    internal void Remember(Guid proposalId, IAgentBufferEditor editor) => _editors[proposalId] = editor;
    internal bool TryTake(Guid proposalId, out IAgentBufferEditor editor) => _editors.Remove(proposalId, out editor!);
}
