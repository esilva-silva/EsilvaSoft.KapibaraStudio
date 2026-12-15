using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Editing;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;

namespace EsilvaSoft.KapibaraStudio.UnitTests;
internal sealed class Buffer(string text) : IAgentBufferEditor
{
    public string Text { get; private set; } = text;

    public bool TryApply(IReadOnlyList<LineDiffTextEdit> edits)
    {
        var simulated = Text;
        foreach (var edit in edits)
        {
            if (edit.Offset < 0 || edit.Length < 0 || edit.Offset + edit.Length > simulated.Length) return false;
            simulated = simulated.Remove(edit.Offset, edit.Length).Insert(edit.Offset, edit.Replacement);
        }

        Text = simulated;
        return true;
    }
}
