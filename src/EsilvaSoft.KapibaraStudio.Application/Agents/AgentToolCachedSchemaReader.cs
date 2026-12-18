using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application.SchemaLearning;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using static EsilvaSoft.KapibaraStudio.Application.Agents.AgentToolReadPolicy;
using static EsilvaSoft.KapibaraStudio.Application.Agents.AgentToolRegistry;
using static EsilvaSoft.KapibaraStudio.Application.Agents.AgentToolValidation;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>
/// <c>get_cached_schema</c>: field names and types already known to the IDE, read only from the autocomplete cache
/// (<see cref="MetadataAccess.Peek"/>, which never schedules a load or a sample) or, when the cache has nothing, from the
/// learned schema store. It never touches MongoDB, never starts learning and never releases a value: only paths, BSON
/// type names and counts. An empty cache is a structured answer, not an error.
/// </summary>
internal sealed class AgentToolCachedSchemaReader(
    IConnectionProfileRepository profileRepository, IAgentPermissionEvaluator permissions, AgentSessionToolPorts? sessionTools,
    AgentToolSessionGate session, AgentToolExecution lifetime, AgentToolReadPolicy readPolicy)
{
    internal async Task<AgentToolInvocationResult> InvokeCachedSchemaAsync(
        AgentPrincipal? principal, AgentInvocationContext? context, AgentOutputDestination? destination,
        AgentOutputDataScope? outputScope, string? argumentsJson, CancellationToken cancellationToken)
    {
        if (!AgentToolReadDispatcher.TryParseGetIndexesArguments(argumentsJson, out var connectionId, out var database, out var collection))
            return AgentToolInvocationResult.Failure(InvalidArguments);
        if (!session.IsSessionCallBound(principal, context, destination, outputScope, GetCachedSchemaToolName, out _) ||
            sessionTools?.MetadataCache is not { } cache)
            return AgentToolInvocationResult.Failure(PermissionDenied);

        var initialLoad = await readPolicy.LoadCurrentPolicyAsync(principal!, cancellationToken).ConfigureAwait(false);
        if (initialLoad.Policy is null)
            return AgentToolInvocationResult.Failure(PermissionDenied, initialLoad.DenialReason);
        var policy = initialLoad.Policy;

        ConnectionProfile profile;
        try
        {
            var profiles = await lifetime.AwaitWithCancellationAsync(profileRepository.GetAllAsync(cancellationToken), cancellationToken)
                .ConfigureAwait(false);
            if (profiles is null) return AgentToolInvocationResult.Failure(PermissionDenied);
            var matching = profiles.Where(item => item?.Id == connectionId).Take(2).ToArray();
            if (matching.Length != 1 || matching[0] is not { SourceGenerationId: { } generation } ||
                generation == Guid.Empty || !IsValidProfileName(matching[0].Name))
                return AgentToolInvocationResult.Failure(PermissionDenied, AgentAuditDecisionReason.ValidationRejected);
            profile = matching[0];
            // Same fail-closed rule as the release gate: the grant pins the profile template, not ENV/vault values.
            if (HasDynamicMongoTarget(profile))
                return AgentToolInvocationResult.Failure(PermissionDenied, AgentAuditDecisionReason.ValidationRejected);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch
        {
            cancellationToken.ThrowIfCancellationRequested();
            return AgentToolInvocationResult.Failure(PermissionDenied, AgentAuditDecisionReason.ExecutionFailed);
        }

        AgentPermissionDecision decision;
        try
        {
            decision = await lifetime.AwaitWithCancellationAsync(permissions.EvaluateAsync(
                new AgentPermissionRequest(principal, AgentPermission.ReadSchema, AgentToolRisk.ReadOnly,
                    AgentNamespaceScope.ForCollection(connectionId, database!, collection!), policy.Revision,
                    profile.IsReadOnly, context, profile.SourceGenerationId!.Value, destination, outputScope),
                cancellationToken), cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch
        {
            cancellationToken.ThrowIfCancellationRequested();
            return AgentToolInvocationResult.Failure(PermissionDenied, AgentAuditDecisionReason.PolicyUnavailable);
        }
        if (decision.PolicyRevision != policy.Revision)
            return AgentToolInvocationResult.Failure(PermissionDenied, AgentAuditDecisionReason.PolicyRevisionMismatch);
        if (!decision.IsAllowed)
            return AgentToolInvocationResult.Failure(PermissionDenied, MapDenialReason(decision.Reason));

        // Authorization can complete after a profile edit or policy revocation. Reject that stale
        // decision before touching either schema source, including the local learned repository.
        if (await readPolicy.RevalidateMetadataProfileAsync(profile, cancellationToken).ConfigureAwait(false) is { } preflightFailure)
            return AgentToolInvocationResult.Failure(PermissionDenied, preflightFailure);
        var beforeRead = await readPolicy.LoadCurrentPolicyAsync(principal!, cancellationToken).ConfigureAwait(false);
        if (beforeRead.Policy is null)
            return AgentToolInvocationResult.Failure(PermissionDenied, beforeRead.DenialReason);
        if (beforeRead.Policy.Revision != policy.Revision)
            return AgentToolInvocationResult.Failure(PermissionDenied, AgentAuditDecisionReason.PolicyRevisionMismatch);

        CachedSchemaResponse response;
        try
        {
            response = await ReadCachedSchemaAsync(cache, profile, database!, collection!, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch
        {
            cancellationToken.ThrowIfCancellationRequested();
            return AgentToolInvocationResult.Failure(PermissionDenied, AgentAuditDecisionReason.ExecutionFailed);
        }

        if (await readPolicy.RevalidateMetadataProfileAsync(profile, cancellationToken).ConfigureAwait(false) is { } failure)
            return AgentToolInvocationResult.Failure(PermissionDenied, failure);
        var finalLoad = await readPolicy.LoadCurrentPolicyAsync(principal!, cancellationToken).ConfigureAwait(false);
        if (finalLoad.Policy is null)
            return AgentToolInvocationResult.Failure(PermissionDenied, finalLoad.DenialReason);
        if (finalLoad.Policy.Revision != policy.Revision)
            return AgentToolInvocationResult.Failure(PermissionDenied, AgentAuditDecisionReason.PolicyRevisionMismatch);

        var json = Json(response);
        if (Utf8ByteCount(json) > MaximumOutputBytes) return AgentToolInvocationResult.Failure(ResultTooLarge);
        cancellationToken.ThrowIfCancellationRequested();
        return AgentToolInvocationResult.Success(json, profile);
    }

    /// <summary>
    /// The answer for a sampled schema already in the cache. Shared with the KapiLab, which builds its synthetic answers
    /// from the same schema inference, so a dataset example carries exactly what this tool would release.
    /// </summary>
    internal static CachedSchemaResponse Sampled(CollectionSchema schema, DateTimeOffset? loadedAt, bool fresh,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(schema);
        var builder = new CachedFieldBuilder();
        foreach (var node in schema.Descendants())
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!builder.TryAdd(node.Path, node.Types.Select(static pair => (pair.Key, (long)pair.Value)),
                    node.PrimaryType, node.Occurrence))
                break;
        }
        return new CachedSchemaResponse(true, "sampled", null, loadedAt, fresh ? "fresh" : "stale", schema.SampleSize, builder.Fields,
            builder.Truncated || schema.IsTruncated);
    }

    /// <summary>The JSON this tool releases for <paramref name="response"/>.</summary>
    internal static string Json(CachedSchemaResponse response) => JsonSerializer.Serialize(response, SessionSerializerOptions);

    private async Task<CachedSchemaResponse> ReadCachedSchemaAsync(IMetadataCache cache, ConnectionProfile profile,
        string database, string collection, CancellationToken cancellationToken)
    {
        // Peek: reads what is already in memory; never schedules a load, a refresh or a sample.
        var sampled = cache.GetSampledSchema(ConnectionIdentity.From(profile), database, collection, MetadataAccess.Peek);
        if (sampled.Value is { } schema)
            return Sampled(schema, sampled.LoadedAt, sampled.Freshness == MetadataFreshness.Fresh, cancellationToken);

        if (sessionTools?.LearnedSchemas is not { } learned)
            return CachedSchemaResponse.None("NoCachedSchema");
        var read = await lifetime.AwaitWithCancellationAsync(
            learned.ReadAvailabilityAsync(LearnedSchemaKey.Create(profile.Id, database, collection), cancellationToken),
            cancellationToken).ConfigureAwait(false);
        if (read.Availability == LearnedSchemaHydrationState.Unavailable)
            return CachedSchemaResponse.None("LearnedSchemaUnavailable");
        if (read.Availability != LearnedSchemaHydrationState.Available || read.Snapshot is not { } snapshot)
            return CachedSchemaResponse.None("NoCachedSchema");

        var trust = LearnedSchemaTrust.Compute(snapshot.LastObservedGenerationId, profile.SourceGenerationId,
            cache.IsConnected(ConnectionIdentity.From(profile)));
        if (!trust.IsServable)
            return CachedSchemaResponse.None("NoCachedSchema");

        var fields = new CachedFieldBuilder();
        foreach (var field in snapshot.Fields)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var types = field.TypeObservations.Select(static pair => (pair.Key, pair.Value)).ToArray();
            var primary = types.Length == 0 ? "unknown"
                : types.OrderByDescending(static pair => pair.Item2).ThenBy(static pair => pair.Item1, StringComparer.Ordinal)
                    .First().Item1;
            if (!fields.TryAdd(string.Join('.', field.Path.Segments), types, primary, field.Frequency))
                break;
        }
        return new CachedSchemaResponse(true, "learned", null, snapshot.LastObservedUtc,
            trust.IsHistorical ? "stale" : "fresh",
            (int)Math.Min(int.MaxValue, Math.Max(0, snapshot.CompleteDocumentObservations)), fields.Fields,
            fields.Truncated || snapshot.IsTruncated);
    }
}
