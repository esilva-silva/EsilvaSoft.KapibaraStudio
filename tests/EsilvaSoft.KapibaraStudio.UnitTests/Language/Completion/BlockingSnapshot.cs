using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Completion;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Text;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.UnitTests.Language.Completion;

internal sealed class BlockingSnapshot(
    string text,
    TextSnapshotVersion version,
    TaskCompletionSource entered,
    ManualResetEventSlim release) : ITextSnapshot
{
    public TextSnapshotVersion Version { get; } = version;
    public int Length => text.Length;
    public char this[int index] => text[index];

    public string GetText(int start, int length)
    {
        entered.TrySetResult();
        Assert.That(release.Wait(TimeSpan.FromSeconds(5)), Is.True, "A leitura de análise bloqueada deve ser liberada pelo teste.");
        return text.Substring(start, length);
    }

    public IReadOnlyList<TextChange>? GetChangesSince(ITextSnapshot previous) => null;
}
