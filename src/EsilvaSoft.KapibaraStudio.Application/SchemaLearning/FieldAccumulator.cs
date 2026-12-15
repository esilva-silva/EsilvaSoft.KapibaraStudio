using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.Application.SchemaLearning;

internal sealed class FieldAccumulator(LearnedFieldPath path, DateTimeOffset now)
{
    public LearnedFieldPath Path { get; } = path;
    public long PresentDocumentObservations { get; set; }
    public Dictionary<string, long> TypeObservations { get; } = new(StringComparer.Ordinal);
    public DateTimeOffset FirstSeenUtc { get; private set; } = now;
    public DateTimeOffset LastSeenUtc { get; private set; } = now;
    public bool IsArray { get; set; }
    public Dictionary<string, long> ArrayElementTypeObservations { get; } = new(StringComparer.Ordinal);
    public long ArrayDocumentObservations { get; set; }
    public bool ArrayTruncated { get; set; }

    public void Touch(DateTimeOffset now)
    {
        if (now < FirstSeenUtc) FirstSeenUtc = now;
        if (now > LastSeenUtc) LastSeenUtc = now;
    }

    public SchemaFieldObservationDelta ToDelta() => new(
        Path, PresentDocumentObservations, TypeObservations, FirstSeenUtc, LastSeenUtc,
        IsArray, ArrayElementTypeObservations, ArrayDocumentObservations, ArrayTruncated);
}
