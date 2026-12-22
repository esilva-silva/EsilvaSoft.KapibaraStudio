using System.Text.Json.Nodes;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

/// <summary>
/// A metadata question: the calls the model makes (a failed call is followed by its correction), whether pages are
/// followed through <c>next</c>, and the answer from the messages the model saw. <paramref name="Collection"/> is the
/// tab's collection (null: a tab without a target).
/// </summary>
internal sealed record ToolFormatMetadataTask(string Name, string? Collection, string Question, IReadOnlyList<ToolFormatMetadataCall> Calls,
    Func<IReadOnlyList<JsonObject>, ToolFormatDatasetAnswer?> Solve, bool Schema = true, bool FollowNext = false)
{
    /// <summary>The plan of a file example; null for the metadata plans.</summary>
    public IReadOnlyList<string>? Plan { get; init; }

    /// <summary>The synthetic workspace a file example reads and proposes in.</summary>
    public ToolFormatWorkspace? Workspace { get; init; }
}
