namespace EsilvaSoft.KapibaraStudio.Autocomplete.Core.Text;


/// <summary>Identity of a document plus a monotonic sequence inside it. Equality means the same text version of the same document.</summary>
public readonly record struct TextSnapshotVersion(long DocumentId, long Sequence)
{
    private static long _lastDocumentId;

    /// <summary>Process-unique identifier for a new document (editor, tab or test document).</summary>
    public static long NewDocumentId() => Interlocked.Increment(ref _lastDocumentId);

    public bool IsSameDocument(TextSnapshotVersion other) => DocumentId == other.DocumentId;

    /// <summary>True only for a later version of the same document; never compares different documents.</summary>
    public bool IsNewerThan(TextSnapshotVersion other) => IsSameDocument(other) && Sequence > other.Sequence;

    public TextSnapshotVersion Next() => this with { Sequence = checked(Sequence + 1) };
}
