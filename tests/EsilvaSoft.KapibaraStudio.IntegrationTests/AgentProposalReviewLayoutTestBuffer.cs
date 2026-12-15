using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EsilvaSoft.KapibaraStudio.Application.Agents.Editing;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

internal sealed class AgentProposalReviewLayoutTestBuffer(string text) : IAgentBufferEditor
{
    public string Text { get; private set; } = text;
    public bool TryApply(IReadOnlyList<LineDiffTextEdit> edits)
    {
        foreach (var edit in edits)
            Text = Text.Remove(edit.Offset, edit.Length).Insert(edit.Offset, edit.Replacement);
        return true;
    }
}
