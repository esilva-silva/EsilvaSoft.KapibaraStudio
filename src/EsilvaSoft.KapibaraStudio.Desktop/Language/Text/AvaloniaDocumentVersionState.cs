using AvaloniaEdit.Document;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Text;

namespace EsilvaSoft.KapibaraStudio.Desktop.Language.Text;

internal sealed class AvaloniaDocumentVersionState
{
    private readonly object _gate = new();
    private readonly Dictionary<ITextSourceVersion, long> _sequences = new(ReferenceEqualityComparer.Instance);
    private long _lastSequence = -1;

    public long DocumentId { get; } = TextSnapshotVersion.NewDocumentId();

    public long GetSequence(ITextSourceVersion version)
    {
        lock (_gate)
        {
            if (_sequences.TryGetValue(version, out var sequence)) return sequence;

            foreach (var (knownVersion, knownSequence) in _sequences)
            {
                if (knownVersion.CompareAge(version) == 0)
                {
                    _sequences.Add(version, knownSequence);
                    return knownSequence;
                }
            }

            sequence = checked(_lastSequence + 1);
            _lastSequence = sequence;
            _sequences.Add(version, sequence);
            return sequence;
        }
    }
}
