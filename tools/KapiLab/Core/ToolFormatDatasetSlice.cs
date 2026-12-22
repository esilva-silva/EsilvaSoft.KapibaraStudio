using MongoDB.Bson;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

/// <summary>
/// The three fixtures hold the same values under other names, so each domain reads its rows in another order (and the
/// held-out one stops before the whole collection): otherwise the evaluation would repeat the numbers of the training.
/// </summary>
internal sealed record ToolFormatDatasetSlice(string Sort, int Maximum, Func<IEnumerable<BsonDocument>, IOrderedEnumerable<BsonDocument>> Order);
