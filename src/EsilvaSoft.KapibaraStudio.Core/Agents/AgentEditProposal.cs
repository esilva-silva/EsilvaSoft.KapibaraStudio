namespace EsilvaSoft.KapibaraStudio.Core.Agents;

/// <summary>
/// An edit proposed by the agent through <c>propose_file_edit</c>. Target path and tab are captured when the proposal
/// is created; <see cref="BaseTextSha256"/> is the lowercase hex SHA-256 of the UTF-8 <see cref="OriginalText"/>.
/// Runtime object: conversations persist only its <see cref="Id"/>. <see cref="ToString"/> omits the texts.
/// </summary>
public sealed record AgentEditProposal(
    Guid Id,
    Guid ConversationId,
    string? TargetPath,
    string? TabId,
    string BaseTextSha256,
    string OriginalText,
    string ProposedText,
    IReadOnlyList<AgentEditHunk> Hunks,
    DateTimeOffset CreatedAt)
{
    /// <summary>Friendly name captured from the editor tab when the target has no filesystem path.</summary>
    public string? TargetName { get; init; }

    /// <summary>Handling authorized by the originating turn, independent of later conversation mode changes.</summary>
    public AgentProposalHandling Handling { get; init; } = AgentProposalHandling.ReviewRequired;

    public int AddedLineCount => Hunks.Sum(static hunk => hunk.AddedLineCount);

    public int RemovedLineCount => Hunks.Sum(static hunk => hunk.RemovedLineCount);

    public override string ToString() =>
        $"{nameof(AgentEditProposal)} {{ Id = {Id}, ConversationId = {ConversationId}, Hunks = {Hunks.Count} }}";
}
