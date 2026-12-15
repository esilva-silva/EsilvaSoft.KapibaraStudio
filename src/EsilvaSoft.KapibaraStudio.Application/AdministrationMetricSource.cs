using System.Globalization;
using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.Application;

public enum AdministrationMetricSource
{
    ServerStatus,
    Topology,
    DatabaseStats,
    CollectionStats,
    ExactCount,
    FilteredExactCount,
    EstimatedCount
}
