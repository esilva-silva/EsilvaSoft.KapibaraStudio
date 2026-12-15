namespace EsilvaSoft.KapibaraStudio.Core.Agents;

/// <summary>
/// One contiguous change. Line numbers are zero-based line indexes. Lines carry no terminator: the editor's own line
/// ending is used when applying. <see cref="AnchorBefore"/>/<see cref="AnchorAfter"/> are up to
/// <c>LineDiff.ContextLines</c> unchanged lines around the change; fewer means the change touches the start/end of the
/// text. They locate the hunk in a buffer that changed elsewhere; a mismatch makes the hunk stale.
/// </summary>
public sealed record AgentEditHunk(
    int Index,
    int OriginalStartLine,
    IReadOnlyList<string> OriginalLines,
    IReadOnlyList<string> ProposedLines,
    AgentEditHunkState State = AgentEditHunkState.Pending)
{
    public int ProposedStartLine { get; init; }

    public IReadOnlyList<string> AnchorBefore { get; init; } = [];

    public IReadOnlyList<string> AnchorAfter { get; init; } = [];

    public int AddedLineCount => ProposedLines.Count;

    public int RemovedLineCount => OriginalLines.Count;
}
