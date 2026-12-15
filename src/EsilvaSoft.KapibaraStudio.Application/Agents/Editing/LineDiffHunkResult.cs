using System.Text;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents.Editing;


/// <summary>Result of applying/reverting one hunk. <see cref="ToString"/> omits the text.</summary>
public sealed record LineDiffHunkResult(LineDiffHunkStatus Status, string? Text, LineDiffTextEdit? Edit = null)
{
    public bool Succeeded => Status == LineDiffHunkStatus.Succeeded;

    internal static LineDiffHunkResult Stale { get; } = new(LineDiffHunkStatus.Stale, null);

    public override string ToString() => $"{nameof(LineDiffHunkResult)} {{ Status = {Status}, Edit = {Edit} }}";
}
