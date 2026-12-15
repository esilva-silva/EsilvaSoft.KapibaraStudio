using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

internal sealed record CollectionMaintenancePlan(
    ConnectionProfile Profile,
    string Database,
    string Collection,
    CollectionMaintenanceKind Kind,
    string Signature,
    CollectionMaintenancePreflight State,
    DateTimeOffset ObservedAt);
