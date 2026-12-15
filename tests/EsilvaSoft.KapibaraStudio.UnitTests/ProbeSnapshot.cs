using AvaloniaEdit.Document;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Completion;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Text;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Desktop.Language.Text;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

/// <summary>Conta as leituras do documento sem alterar o contrato; igual ao usado em <c>TokenCacheTests</c>.</summary>
internal sealed class ProbeSnapshot(ITextSnapshot inner) : ITextSnapshot
{
    private readonly ITextSnapshot _inner = inner;
    private int _readCount;
    public int ReadCount => Volatile.Read(ref _readCount);
    public TextSnapshotVersion Version => _inner.Version;
    public int Length => _inner.Length;
    public char this[int index] => _inner[index];
    public string GetText(int start, int length)
    {
        Interlocked.Increment(ref _readCount);
        return _inner.GetText(start, length);
    }
    public IReadOnlyList<TextChange>? GetChangesSince(ITextSnapshot previous) =>
        _inner.GetChangesSince(previous is ProbeSnapshot probe ? probe._inner : previous);
}
