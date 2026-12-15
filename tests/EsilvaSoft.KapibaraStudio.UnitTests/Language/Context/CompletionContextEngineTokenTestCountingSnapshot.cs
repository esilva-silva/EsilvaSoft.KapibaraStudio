using System.Reflection;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Context;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Syntax;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Text;

namespace EsilvaSoft.KapibaraStudio.UnitTests.Language.Context;

/// <summary>Conta materializações do documento: tokens reaproveitados não podem custar uma nova leitura do texto.</summary>
internal sealed class CompletionContextEngineTokenTestCountingSnapshot(ITextSnapshot inner) : ITextSnapshot
{
    private int _reads;
    public int Reads => Volatile.Read(ref _reads);
    public TextSnapshotVersion Version => inner.Version;
    public int Length => inner.Length;
    public char this[int index] => inner[index];
    public string GetText(int start, int length)
    {
        Interlocked.Increment(ref _reads);
        return inner.GetText(start, length);
    }
    public IReadOnlyList<TextChange>? GetChangesSince(ITextSnapshot previous) =>
        inner.GetChangesSince(previous is CompletionContextEngineTokenTestCountingSnapshot other ? other.Inner : previous);
    private ITextSnapshot Inner => inner;
}
