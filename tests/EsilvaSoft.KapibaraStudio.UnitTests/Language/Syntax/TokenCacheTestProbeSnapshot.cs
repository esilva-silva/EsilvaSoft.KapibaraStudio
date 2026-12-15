using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Syntax;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Text;

namespace EsilvaSoft.KapibaraStudio.UnitTests.Language.Syntax;

internal sealed class TokenCacheTestProbeSnapshot(ITextSnapshot inner, Action? onRead = null) : ITextSnapshot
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
    public IReadOnlyList<TextChange>? GetChangesSince(ITextSnapshot previous) =>
        _inner.GetChangesSince(previous is TokenCacheTestProbeSnapshot probe ? probe._inner : previous);
}
