using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Editing;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Desktop.Agents;

/// <summary>
/// Buffer of one editor tab as seen by the proposal applier. Implemented by the view that shows the tab
/// (<c>WorkspaceTabView</c>): <see cref="TryApply"/> replaces only the given regions inside a single undo group
/// (<c>document.RunUpdate()</c> + <c>Replace</c>), never by assigning the whole text, and nothing is saved to disk.
/// </summary>
public interface IAgentBufferEditor
{
    /// <summary>Current buffer text (unsaved changes included).</summary>
    string Text { get; }

    /// <summary>
    /// Applies the edits in the given order; each offset is relative to the text after the previous edits. Returns
    /// false (and changes nothing) when the editor is no longer showing the tab.
    /// </summary>
    bool TryApply(IReadOnlyList<LineDiffTextEdit> edits);

    /// <summary>Applies one reviewed hunk so editor adapters can retain a document anchor for a later Revert.</summary>
    bool TryApplyHunk(Guid proposalId, int hunkIndex, bool reverting, LineDiffTextEdit edit) =>
        TryApplyHunks([new AgentHunkTextEdit(proposalId, hunkIndex, edit)], reverting);

    /// <summary>Applies ordered edits while retaining the identity of each hunk for editor anchors.</summary>
    bool TryApplyHunks(IReadOnlyList<AgentHunkTextEdit> edits, bool reverting) =>
        TryApply(edits.Select(static item => item.Edit).ToArray());

    /// <summary>Current zero-based line tracked for a hunk, when the editor has a live document anchor.</summary>
    int? GetHunkLineHint(Guid proposalId, int hunkIndex) => null;
}
