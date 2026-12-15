namespace EsilvaSoft.KapibaraStudio.Autocomplete.Core.Text;

/// <summary>
/// Immutable text of one document version, safe to read from worker threads. Offsets are UTF-16 code units, identical
/// to AvaloniaEdit. Implementations must not copy the document to create a snapshot (Desktop: TextDocument.CreateSnapshot()).
/// </summary>
public interface ITextSnapshot
{
    /// <summary>Monotonic within the document; versions of different documents are not comparable.</summary>
    TextSnapshotVersion Version { get; }

    int Length { get; }

    char this[int index] { get; }

    string GetText(int start, int length);

    /// <summary>
    /// Ordered changes that turn <paramref name="previous"/> into this snapshot (each one in the coordinates left by the
    /// previous change); empty for the same version; <see langword="null"/> when unknown: another document, a newer or
    /// unrelated snapshot, or history that is no longer available. Callers must then treat the whole text as changed.
    /// </summary>
    IReadOnlyList<TextChange>? GetChangesSince(ITextSnapshot previous);

    string GetText(TextSpan span) => GetText(span.Start, span.Length);

    /// <summary>Copies a range without allocating a string (e.g. into a pooled buffer for the lexer).</summary>
    void CopyTo(int start, Span<char> destination)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(start);
        ArgumentOutOfRangeException.ThrowIfGreaterThan((long)start + destination.Length, Length, nameof(destination));
        for (var index = 0; index < destination.Length; index++) destination[index] = this[start + index];
    }
}
