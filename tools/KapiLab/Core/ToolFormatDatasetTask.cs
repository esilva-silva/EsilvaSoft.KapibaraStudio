namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

/// <summary>
/// A question and how to answer it from what the model saw. While <paramref name="NeedsMore"/> holds and the last message
/// has <c>next</c>, the model follows it with exactly those arguments (the documents seen accumulate across pages).
/// </summary>
internal sealed record ToolFormatDatasetTask(string Name, string Question, Func<ToolFormatDatasetVisible, ToolFormatDatasetAnswer?> Solve, Func<ToolFormatDatasetVisible, bool>? NeedsMore = null);
