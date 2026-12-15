using System.Text;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents.Editing;

/// <summary>Outcome of applying or reverting one hunk on a given text.</summary>
public enum LineDiffHunkStatus
{
    /// <summary>The hunk was located; <see cref="LineDiffHunkResult.Text"/> and <see cref="LineDiffHunkResult.Edit"/> are set.</summary>
    Succeeded,

    /// <summary>The expected lines (with anchors) are no longer present, or are ambiguous; nothing changed.</summary>
    Stale,
}
