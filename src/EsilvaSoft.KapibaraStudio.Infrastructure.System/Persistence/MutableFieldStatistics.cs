using EsilvaSoft.KapibaraStudio.Application.SchemaLearning;
using LiteDB;

namespace EsilvaSoft.KapibaraStudio.Infrastructure;

internal sealed class MutableFieldStatistics
{
    private readonly Dictionary<string, long> _types = new(StringComparer.Ordinal);
    private readonly Dictionary<string, long> _elementTypes = new(StringComparer.Ordinal);
    private long _present;
    private long _eligible;
    private long _arrayObservations;
    private long _firstSeenTicks = long.MaxValue;
    private long _lastSeenTicks = long.MinValue;
    private bool _isArray;
    private bool _arrayTruncated;

    public static MutableFieldStatistics ForNewPath(long eligibleIncrement) => new() { _eligible = eligibleIncrement };

    public static MutableFieldStatistics From(LearnedFieldStatistics field, long eligibleIncrement)
    {
        var statistics = new MutableFieldStatistics
        {
            _present = field.PresentDocumentObservations,
            _eligible = LiteDbSchemaLearning.Saturating(field.EligibleDocumentObservations, eligibleIncrement),
            _arrayObservations = field.ArrayDocumentObservations,
            _firstSeenTicks = field.FirstSeenUtc.UtcTicks,
            _lastSeenTicks = field.LastSeenUtc.UtcTicks,
            _isArray = field.IsArray,
            _arrayTruncated = field.ArrayTruncated
        };
        foreach (var pair in field.TypeObservations) statistics._types[pair.Key] = pair.Value;
        foreach (var pair in field.ArrayElementTypeObservations) statistics._elementTypes[pair.Key] = pair.Value;
        return statistics;
    }

    public void Add(SchemaFieldObservationDelta field)
    {
        _present = LiteDbSchemaLearning.Saturating(_present, field.PresentDocumentObservations);
        _arrayObservations = LiteDbSchemaLearning.Saturating(_arrayObservations, field.ArrayDocumentObservations);
        _firstSeenTicks = Math.Min(_firstSeenTicks, field.FirstSeenUtc.UtcTicks);
        _lastSeenTicks = Math.Max(_lastSeenTicks, field.LastSeenUtc.UtcTicks);
        _isArray |= field.IsArray;
        _arrayTruncated |= field.ArrayTruncated;
        Accumulate(_types, field.TypeObservations);
        Accumulate(_elementTypes, field.ArrayElementTypeObservations);
    }

    public BsonDocument ToDocument(LearnedFieldPath path)
    {
        var segments = new BsonArray();
        foreach (var segment in path.Segments) segments.Add(segment);
        return new BsonDocument
        {
            ["Path"] = segments,
            ["PresentDocumentObservations"] = _present,
            ["EligibleDocumentObservations"] = _eligible,
            ["TypeObservations"] = ToCounters(_types),
            ["FirstSeenUtc"] = _firstSeenTicks == long.MaxValue ? 0L : _firstSeenTicks,
            ["LastSeenUtc"] = _lastSeenTicks == long.MinValue ? 0L : _lastSeenTicks,
            ["IsArray"] = _isArray,
            ["ArrayElementTypeObservations"] = ToCounters(_elementTypes),
            ["ArrayDocumentObservations"] = _arrayObservations,
            ["ArrayTruncated"] = _arrayTruncated
        };
    }

    private static void Accumulate(Dictionary<string, long> target, IReadOnlyDictionary<string, long> source)
    {
        foreach (var pair in source)
            target[pair.Key] = LiteDbSchemaLearning.Saturating(target.TryGetValue(pair.Key, out var current) ? current : 0L, pair.Value);
    }

    private static BsonArray ToCounters(Dictionary<string, long> counters)
    {
        var array = new BsonArray();
        foreach (var pair in counters.OrderBy(pair => pair.Key, StringComparer.Ordinal))
            array.Add(new BsonDocument { ["Type"] = pair.Key, ["Count"] = pair.Value });
        return array;
    }
}
