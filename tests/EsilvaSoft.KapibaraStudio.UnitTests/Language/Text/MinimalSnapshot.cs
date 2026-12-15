using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Text;

namespace EsilvaSoft.KapibaraStudio.UnitTests.Language.Text;

internal sealed class MinimalSnapshot(string text) : ITextSnapshot
{
    public TextSnapshotVersion Version => default;
    public int Length => text.Length;
    public char this[int index] => text[index];
    public string GetText(int start, int length) => text.Substring(start, length);
    public IReadOnlyList<TextChange>? GetChangesSince(ITextSnapshot previous) => null;
}
