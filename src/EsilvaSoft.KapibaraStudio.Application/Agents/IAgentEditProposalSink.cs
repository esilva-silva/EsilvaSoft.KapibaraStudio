using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;


/// <summary>
/// Implemented by the Desktop: receives a proposal from <c>propose_file_edit</c>, shows it in the conversation that
/// originated it and answers at once, without waiting for the user. It never writes to disk.
/// <para>
/// The agent only sees redacted text. A hunk that introduces a redaction marker absent from the original
/// (<see cref="AgentRedactionMarkers.IntroducesRedactionMarker(AgentEditHunk)"/>) would overwrite a real secret with the
/// marker: the producer (<c>propose_file_edit</c>) refuses it, and a sink must never auto-apply such a hunk
/// (<see cref="AgentProposalHandling.AutoApplyToBuffer"/> degrades to review for it).
/// </para>
/// </summary>
public interface IAgentEditProposalSink
{
    AgentEditProposalSubmission Submit(AgentEditProposal proposal);
}
