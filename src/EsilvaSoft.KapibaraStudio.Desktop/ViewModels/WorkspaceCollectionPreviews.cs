using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

internal sealed class WorkspaceCollectionPreviews(WorkspaceService workspace)
{
    private static string T(string key) => LocalizationViewModel.Current.Resolve(key);

    private static readonly string[] CollectionMaintenanceSources = ["hello", "listCollections", "collStats", "getCollectionValidation"];
    private static readonly JsonSerializerOptions CollectionMaintenanceJsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
    };

    internal async Task<ViewDependencyResolution> LoadDependenciesAsync(ConnectionProfile profile, string database, string view,
        CancellationToken cancellationToken)
    {
        var viewJson = await workspace.GetCollectionDefinitionAsync(profile, database, view, cancellationToken);
        var viewDefinition = ParseViewNamespaceDefinition(viewJson);
        if (viewDefinition is not { IsView: true, ViewOn: not null })
        {
            throw new InvalidOperationException(T("selectedNamespaceIsNotView"));
        }

        return await ViewDependencyChain.ResolveAsync(
            view,
            viewDefinition.ViewOn,
            async (name, token) => ParseViewNamespaceDefinition(
                await workspace.GetCollectionDefinitionAsync(profile, database, name, token)),
            cancellationToken);
    }

    private static ViewNamespaceDefinition? ParseViewNamespaceDefinition(string definitionJson)
    {
        using var json = JsonDocument.Parse(definitionJson);
        var root = json.RootElement;
        if (!root.TryGetProperty("type", out var type))
        {
            return null;
        }

        var isView = string.Equals(type.GetString(), "view", StringComparison.Ordinal);
        if (!isView)
        {
            return new ViewNamespaceDefinition(false);
        }

        var viewOn = root.TryGetProperty("options", out var options)
            && options.TryGetProperty("viewOn", out var source)
            ? source.GetString()
            : null;
        return new ViewNamespaceDefinition(true, viewOn);
    }

    internal async Task<(string View, string Destination, string? Count)> ReadMaterializationAsync(
        ConnectionProfile profile, string database, string view, string destination, CancellationToken cancellationToken)
    {
        string? destinationCount = null;
        var viewDefinition = await workspace.GetCollectionDefinitionAsync(profile, database, view, cancellationToken);
        var destinationDefinition = await workspace.GetCollectionDefinitionAsync(profile, database, destination, cancellationToken);
        if (destinationDefinition != "{}")
        {
            try
            {
                var stats = await workspace.GetCollectionStatsAsync(profile, database, destination, cancellationToken);
                destinationCount = ReadCountFromStats(stats);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                destinationCount = null;
            }
        }
        return (viewDefinition, destinationDefinition, destinationCount);
    }

    private static string? ReadCountFromStats(string statsJson)
    {
        try
        {
            using var json = JsonDocument.Parse(statsJson);
            if (!json.RootElement.TryGetProperty("count", out var count))
                return null;
            if (count.ValueKind == JsonValueKind.Number)
                return count.GetRawText();
            if (count.ValueKind == JsonValueKind.Object
                && count.TryGetProperty("$numberLong", out var longValue))
                return longValue.GetString();
        }
        catch (JsonException)
        {
            // The collision remains visible even when an older server returns unrecognized stats.
        }

        return null;
    }

    internal async Task<CollectionMaintenancePreflight> ReadMaintenanceAsync(
        ConnectionProfile profile,
        string database,
        string collection,
        CancellationToken cancellationToken)
    {
        var topology = await workspace.GetTopologyAsync(profile, cancellationToken);
        var definition = await workspace.GetCollectionDefinitionAsync(profile, database, collection, cancellationToken);
        using (var parsed = JsonDocument.Parse(definition))
        {
            if (!parsed.RootElement.TryGetProperty("type", out var type)
                || !string.Equals(type.GetString(), "collection", StringComparison.Ordinal))
                throw new InvalidOperationException(T("collectionMaintenanceCollectionRequired"));
        }

        var stats = await workspace.GetCollectionStatsAsync(profile, database, collection, cancellationToken);
        var validation = await workspace.GetCollectionValidationAsync(profile, database, collection, cancellationToken);
        return new CollectionMaintenancePreflight(
            database,
            collection,
            topology,
            definition,
            stats,
            validation,
            CollectionMaintenancePreflight.ExpectedSource,
            DateTimeOffset.UtcNow).Validate(database, collection);
    }

    internal static string FormatMaintenancePreview(CollectionMaintenancePlan plan, string validator,
        CollectionValidationLevel level, CollectionValidationAction action)
    {
        var topology = DescribeTopology(plan.State.TopologyJson);
        var risk = T("collectionMaintenanceCollModRisk");
        var capability = topology.IsRouter
            ? T("collectionMaintenanceCapabilityRouter")
            : topology.IsReplicaSetPrimary
                ? T("collectionMaintenanceCapabilityPrimary")
                : topology.IsReplicaSetMember
                    ? T("collectionMaintenanceCapabilityReplicaMember")
                    : T("collectionMaintenanceCapabilityUnknown");
        return JsonSerializer.Serialize(new
        {
            operation = plan.Kind.ToString(),
            target = new { plan.Database, plan.Collection },
            capability,
            risk,
            prerequisites = T("collectionMaintenancePrerequisites"),
            resourceLimits = T("collectionMaintenanceResourceLimits"),
            source = CollectionMaintenanceSources,
            observedAt = plan.ObservedAt,
            before = PresentCollectionMaintenanceState(plan.State),
            after = plan.Kind == CollectionMaintenanceKind.ConfigureValidation
                ? new
                {
                    validator,
                    validationLevel = level.ToString(),
                    validationAction = action.ToString()
                }
                : null
        }, CollectionMaintenanceJsonOptions);
    }

    internal static string FormatMaintenanceResult(CollectionMaintenancePlan plan, CollectionMaintenancePreflight after,
        string commandResult)
    {
        return JsonSerializer.Serialize(new
        {
            operation = plan.Kind.ToString(),
            target = new { plan.Database, plan.Collection },
            completedAt = DateTimeOffset.UtcNow,
            commandResult,
            before = PresentCollectionMaintenanceState(plan.State),
            after = PresentCollectionMaintenanceState(after)
        }, CollectionMaintenanceJsonOptions);
    }

    private static CollectionMaintenanceTopology DescribeTopology(string json)
    {
        using var parsed = JsonDocument.Parse(json);
        var root = parsed.RootElement;
        var isRouter = root.TryGetProperty("msg", out var message) && message.GetString() == "isdbgrid";
        var replica = root.TryGetProperty("setName", out var setName) && setName.ValueKind == JsonValueKind.String;
        var primary = root.TryGetProperty("isWritablePrimary", out var writable) && writable.ValueKind == JsonValueKind.True;
        return new CollectionMaintenanceTopology(isRouter, replica, primary);
    }

    private static object PresentCollectionMaintenanceState(CollectionMaintenancePreflight state) => new
    {
        topology = ParseElement(state.TopologyJson),
        definition = ParseElement(state.DefinitionJson),
        statistics = ParseElement(state.StatisticsJson),
        validation = new
        {
            validator = ParseElement(state.Validation.ValidatorJson),
            validationLevel = state.Validation.ValidationLevel.ToString(),
            validationAction = state.Validation.ValidationAction.ToString()
        },
        source = state.Source,
        observedAt = state.ObservedAt,
        fingerprint = state.Fingerprint
    };

    private static JsonElement ParseElement(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }
}
