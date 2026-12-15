using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Syntax;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Text;

namespace EsilvaSoft.KapibaraStudio.UnitTests.Language.Syntax;

internal sealed class SyntaxTreeCacheTestProbeSnapshot(ITextSnapshot inner, Action? onRead = null, Action? onHistory = null) : ITextSnapshot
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
        onRead?.Invoke();
        return _inner.GetText(start, length);
    }
    public IReadOnlyList<TextChange>? GetChangesSince(ITextSnapshot previous)
    {
        onHistory?.Invoke();
        return _inner.GetChangesSince(previous is SyntaxTreeCacheTestProbeSnapshot probe ? probe._inner : previous);
    }
}
