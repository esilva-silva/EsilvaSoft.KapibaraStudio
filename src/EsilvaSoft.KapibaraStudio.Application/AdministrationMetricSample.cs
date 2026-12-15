using System.Globalization;
using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.Application;

public sealed record AdministrationMetricSample(
    Guid ProfileId,
    Guid? SourceGenerationId,
    AdministrationMetricSource Source,
    DateTimeOffset ObservedAt,
    string? Database,
    string? Collection,
    IReadOnlyList<AdministrationMetric> Metrics);
