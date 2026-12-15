using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Editing;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

internal sealed class MemoryEditor(string text) : IAgentBufferEditor
{
    private readonly object _gate = new();
    private string _text = text;

    public string Text
    {
        get { lock (_gate) return _text; }
    }

    public bool TryApply(IReadOnlyList<LineDiffTextEdit> edits)
    {
        lock (_gate)
        {
            foreach (var edit in edits)
            {
                if (edit.Offset < 0 || edit.Length < 0 || edit.Offset + edit.Length > _text.Length) return false;
                _text = string.Concat(_text.AsSpan(0, edit.Offset), edit.Replacement, _text.AsSpan(edit.Offset + edit.Length));
            }

            return true;
        }
    }
}
