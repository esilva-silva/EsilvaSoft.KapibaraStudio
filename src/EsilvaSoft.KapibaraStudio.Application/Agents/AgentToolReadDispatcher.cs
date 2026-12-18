using System.Buffers;
using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using static EsilvaSoft.KapibaraStudio.Application.Agents.AgentToolReadPolicy;
using static EsilvaSoft.KapibaraStudio.Application.Agents.AgentToolRegistry;
using static EsilvaSoft.KapibaraStudio.Application.Agents.AgentToolValidation;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

internal sealed class AgentToolReadDispatcher(
    IConnectionProfileRepository profileRepository, AgentToolReadPolicy readPolicy, IAgentPermissionEvaluator permissions,
    IMongoMetadataSource? metadata, IAgentMongoIndexSource? indexes, TimeSpan executionTimeout,
    AgentSessionToolPorts? sessionTools, AgentToolCatalog catalog, AgentToolSessionGate session, AgentToolExecution lifetime)
{
    private readonly AgentToolFileProposal _proposal = new(sessionTools, session);
    private readonly AgentToolSnapshotReader _snapshots = new(sessionTools, session, readPolicy);
    private readonly AgentToolCachedSchemaReader _schema = new(profileRepository, permissions, sessionTools, session, lifetime, readPolicy);
    private const int MaximumConnections = 200;

    internal async Task<AgentToolInvocationResult> DispatchAsync(
        AgentPrincipal? principal,
        AgentInvocationContext? invocationContext,
        AgentOutputDestination? destination,
        AgentOutputDataScope? outputDataScope,
        string? name,
        string? argumentsJson,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (catalog.FindDescriptorForInvocation(principal, invocationContext, name) is null)
            return AgentToolInvocationResult.Failure(UnknownTool);
        // A per-session channel reaches only the connections of its turn plan (null = all, empty = none).
        if (session.SessionConnectionDenial(principal, name, argumentsJson) is { } connectionDenial)
            return connectionDenial;
        if (name == GetCachedSchemaToolName)
            return await _schema.InvokeCachedSchemaAsync(principal, invocationContext, destination, outputDataScope,
                argumentsJson, cancellationToken).ConfigureAwait(false);
        if (name == GetWorkspaceContextToolName)
            return _snapshots.InvokeWorkspaceContext(principal, invocationContext, destination, outputDataScope, argumentsJson,
                cancellationToken);
        if (name == ReadWorkspaceFileToolName)
            return await _proposal.InvokeReadWorkspaceFileAsync(principal, invocationContext, destination, outputDataScope,
                argumentsJson, cancellationToken).ConfigureAwait(false);
        if (name == ProposeFileEditToolName)
            return await _proposal.InvokeProposeFileEditAsync(principal, invocationContext, destination, outputDataScope,
                argumentsJson, cancellationToken).ConfigureAwait(false);
        if (name is ListDatabasesToolName or ListCollectionsToolName)
            return await InvokeMetadataAsync(principal, invocationContext, destination, outputDataScope,
                name, argumentsJson, cancellationToken).ConfigureAwait(false);
        if (name is GetQueryResultsToolName or GetQueryDiagnosticsToolName)
            return await _snapshots.InvokeQuerySnapshotAsync(principal, invocationContext, destination, outputDataScope, name,
                argumentsJson, cancellationToken).ConfigureAwait(false);
        if (name is GetIndexesToolName or GetSearchIndexesToolName)
            return await InvokeIndexesAsync(principal, invocationContext, destination, outputDataScope,
                name, argumentsJson, cancellationToken).ConfigureAwait(false);
        if (name != ListConnectionsToolName) return AgentToolInvocationResult.Failure(UnknownTool);
        return await InvokeConnectionsAsync(principal, invocationContext, destination, outputDataScope,
            argumentsJson, cancellationToken).ConfigureAwait(false);
    }

    private async Task<AgentToolInvocationResult> InvokeConnectionsAsync(
        AgentPrincipal? principal,
        AgentInvocationContext? invocationContext,
        AgentOutputDestination? destination,
        AgentOutputDataScope? outputDataScope,
        string? argumentsJson,
        CancellationToken cancellationToken)
    {
        if (!IsClosedEmptyObject(argumentsJson)) return AgentToolInvocationResult.Failure(InvalidArguments);
        if (principal is null) return AgentToolInvocationResult.Failure(PermissionDenied);
        if (!IsCompleteInvocationContext(invocationContext) || destination is null ||
            outputDataScope != AgentOutputDataScope.Metadata || !IsValidDestination(destination, invocationContext!))
            return AgentToolInvocationResult.Failure(PermissionDenied);

        // A valid current policy is checked before even enumerating local profile names.
        var initialLoad = await readPolicy.LoadCurrentPolicyAsync(principal, cancellationToken).ConfigureAwait(false);
        if (initialLoad.Policy is null)
            return AgentToolInvocationResult.Failure(PermissionDenied, initialLoad.DenialReason);
        var initialPolicy = initialLoad.Policy;

        IReadOnlyList<ConnectionProfile> loaded;
        try
        {
            loaded = await lifetime.AwaitWithCancellationAsync(profileRepository.GetAllAsync(cancellationToken), cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch
        {
            cancellationToken.ThrowIfCancellationRequested();
            return AgentToolInvocationResult.Failure(PermissionDenied, AgentAuditDecisionReason.ExecutionFailed);
        }

        // Freeze the internal profiles before any per-profile policy reads. Only allowlisted fields are projected.
        ConnectionProfile?[] snapshot;
        try
        {
            if (loaded is null) return AgentToolInvocationResult.Failure(PermissionDenied);
            snapshot = loaded.Cast<ConnectionProfile?>().ToArray();
        }
        catch
        {
            cancellationToken.ThrowIfCancellationRequested();
            return AgentToolInvocationResult.Failure(PermissionDenied);
        }

        var authorized = new List<ConnectionSummary>(MaximumConnections + 1);
        var authorizedProfiles = new List<ConnectionProfile>(MaximumConnections + 1);
        var authorizedSnapshots = new Dictionary<Guid, AuthorizedConnectionSnapshot>(MaximumConnections);
        var outputBytes = Utf8ByteCount("{\"connections\":[") + Utf8ByteCount("],\"truncated\":false}");
        var truncated = false;
        foreach (var profile in snapshot)
        {
            cancellationToken.ThrowIfCancellationRequested();
            // Outside the turn plan of a per-session channel: skipped before validation, so a profile the channel may
            // not see can neither be listed nor make the whole listing fail.
            if (profile is not null && profile.Id != Guid.Empty &&
                !session.IsConnectionInSessionScope(principal, invocationContext, profile.Id)) continue;
            if (profile is null || profile.Id == Guid.Empty || profile.SourceGenerationId is not Guid generationId || generationId == Guid.Empty ||
                !IsValidProfileName(profile.Name))
                return AgentToolInvocationResult.Failure(PermissionDenied, AgentAuditDecisionReason.ValidationRejected);

            AgentPermissionDecision decision;
            try
            {
                decision = await lifetime.AwaitWithCancellationAsync(permissions.EvaluateAsync(
                    new AgentPermissionRequest(
                        principal,
                        AgentPermission.ReadMetadata,
                        AgentToolRisk.ReadOnly,
                        AgentNamespaceScope.ForConnection(profile.Id),
                        initialPolicy.Revision,
                        profile.IsReadOnly,
                        invocationContext,
                        generationId,
                        destination,
                        outputDataScope),
                    cancellationToken), cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch
            {
                cancellationToken.ThrowIfCancellationRequested();
                return AgentToolInvocationResult.Failure(PermissionDenied, AgentAuditDecisionReason.PolicyUnavailable);
            }

            if (decision.PolicyRevision != initialPolicy.Revision)
                return AgentToolInvocationResult.Failure(PermissionDenied, AgentAuditDecisionReason.PolicyRevisionMismatch);
            if (!decision.IsAllowed)
            {
                if (decision.Reason == AgentPermissionDenialReason.MissingGrant) continue;
                return AgentToolInvocationResult.Failure(PermissionDenied, MapDenialReason(decision.Reason));
            }

            if (authorized.Count == MaximumConnections)
            {
                truncated = true;
                break;
            }

            // A user-defined name is arbitrary text and can contain credentials. External recipients receive
            // only an ID-derived alias; pattern matching cannot prove that a free-text name contains no secret.
            var outputName = destination.IsExternal
                ? $"Conexão {profile.Id:D}"
                : profile.Name;
            var summary = new ConnectionSummary(profile.Id, outputName, profile.IsReadOnly);
            if (Utf8ByteCount(outputName) > MaximumOutputBytes)
            {
                if (authorized.Count == 0) return AgentToolInvocationResult.Failure(ResultTooLarge);
                truncated = true;
                break;
            }

            var itemJson = JsonSerializer.SerializeToUtf8Bytes(summary, SerializerOptions);
            var itemBytes = itemJson.Length + (authorized.Count == 0 ? 0 : 1);
            if (outputBytes + itemBytes > MaximumOutputBytes)
            {
                if (authorized.Count == 0) return AgentToolInvocationResult.Failure(ResultTooLarge);
                truncated = true;
                break;
            }

            if (!authorizedSnapshots.TryAdd(profile.Id, new AuthorizedConnectionSnapshot(generationId, profile.Name, summary)))
                return AgentToolInvocationResult.Failure(PermissionDenied);
            authorized.Add(summary);
            authorizedProfiles.Add(profile);
            outputBytes += itemBytes;
        }

        // Revalidate the projected values and origin after all asynchronous permission reads. This does not
        // replace the eventual transport's authorization check at the point it releases output.
        if (await readPolicy.RevalidateProfilesAsync(authorizedSnapshots, cancellationToken,
                id => session.IsConnectionInSessionScope(principal, invocationContext, id)).ConfigureAwait(false) is { } revalidationFailure)
            return AgentToolInvocationResult.Failure(PermissionDenied, revalidationFailure);

        // Keep policy validation last, including revocation during the final profile read.
        var finalLoad = await readPolicy.LoadCurrentPolicyAsync(principal, cancellationToken).ConfigureAwait(false);
        if (finalLoad.Policy is null)
            return AgentToolInvocationResult.Failure(PermissionDenied, finalLoad.DenialReason);
        if (finalLoad.Policy.Revision != initialPolicy.Revision)
            return AgentToolInvocationResult.Failure(PermissionDenied, AgentAuditDecisionReason.PolicyRevisionMismatch);

        var output = new ListConnectionsResponse(authorized, truncated);
        var json = JsonSerializer.Serialize(output, SerializerOptions);
        if (Encoding.UTF8.GetByteCount(json) > MaximumOutputBytes)
            return AgentToolInvocationResult.Failure(ResultTooLarge);
        cancellationToken.ThrowIfCancellationRequested();
        return AgentToolInvocationResult.Success(json, authorizedProfiles);
    }

    private async Task<AgentToolInvocationResult> InvokeMetadataAsync(
        AgentPrincipal? principal, AgentInvocationContext? context, AgentOutputDestination? destination,
        AgentOutputDataScope? outputScope, string name, string? argumentsJson, CancellationToken cancellationToken)
    {
        if (!TryParseMetadataArguments(name, argumentsJson, out var connectionId, out var database, out var skip))
            return AgentToolInvocationResult.Failure(InvalidArguments);
        if (principal is null || !IsCompleteInvocationContext(context) || destination is null ||
            !IsValidDestination(destination, context!) || outputScope != AgentOutputDataScope.Metadata || metadata is null)
            return AgentToolInvocationResult.Failure(PermissionDenied);

        var initialLoad = await readPolicy.LoadCurrentPolicyAsync(principal, cancellationToken).ConfigureAwait(false);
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
            if (HasDynamicMongoTarget(profile))
                return AgentToolInvocationResult.Failure(PermissionDenied, AgentAuditDecisionReason.ValidationRejected);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch
        {
            cancellationToken.ThrowIfCancellationRequested();
            return AgentToolInvocationResult.Failure(PermissionDenied, AgentAuditDecisionReason.ExecutionFailed);
        }

        var generationId = profile.SourceGenerationId!.Value;
        // A scoped grant permits enumerating only to discover its own names. No result is released by this preflight.
        var hasEligibleGrant = policy.Grants.Any(grant => grant.PrincipalId == principal.Id &&
            grant.Scope.ConnectionId == connectionId && grant.SourceGenerationId == generationId &&
            grant.Permission == AgentPermission.ReadMetadata && grant.InvocationScope.Covers(context!) &&
            grant.Destination == destination && grant.OutputDataScope == outputScope &&
            (database is null || grant.Scope.DatabaseName is null ||
             string.Equals(grant.Scope.DatabaseName, database, StringComparison.Ordinal)));
        if (!hasEligibleGrant)
            return AgentToolInvocationResult.Failure(PermissionDenied, AgentAuditDecisionReason.PermissionMissing);

        if (await readPolicy.RevalidateMetadataProfileAsync(profile, cancellationToken).ConfigureAwait(false) is { } preflightFailure)
            return AgentToolInvocationResult.Failure(PermissionDenied, preflightFailure);
        var beforeRead = await readPolicy.LoadCurrentPolicyAsync(principal, cancellationToken).ConfigureAwait(false);
        if (beforeRead.Policy is null)
            return AgentToolInvocationResult.Failure(PermissionDenied, beforeRead.DenialReason);
        if (beforeRead.Policy.Revision != policy.Revision)
            return AgentToolInvocationResult.Failure(PermissionDenied, AgentAuditDecisionReason.PolicyRevisionMismatch);

        IReadOnlyList<string> names;
        bool overflow;
        try
        {
            if (name == ListDatabasesToolName)
            {
                var result = await lifetime.AwaitWithCancellationAsync(
                    metadata.ListDatabaseNamesBoundedAsync(profile, 10_000, cancellationToken), cancellationToken)
                    .ConfigureAwait(false);
                names = result?.Items!;
                overflow = result?.Overflow ?? true;
            }
            else
            {
                var result = await lifetime.AwaitWithCancellationAsync(
                    metadata.ListCollectionNamesBoundedAsync(profile, database!, 10_000, cancellationToken), cancellationToken)
                    .ConfigureAwait(false);
                if (result is null || result.Overflow || result.Items is null || result.Items.Count > 10_000)
                    return AgentToolInvocationResult.Failure(ResultTooLarge, AgentAuditDecisionReason.LimitExceeded);
                names = result.Items.Select(item => item?.Name!).ToArray();
                overflow = false;
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch
        {
            cancellationToken.ThrowIfCancellationRequested();
            return AgentToolInvocationResult.Failure(PermissionDenied, AgentAuditDecisionReason.ExecutionFailed);
        }
        if (overflow || names is null || names.Count > 10_000)
            return AgentToolInvocationResult.Failure(ResultTooLarge, AgentAuditDecisionReason.LimitExceeded);

        var allowed = new List<string>(names.Count);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in names)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!IsSafeMetadataName(item) || !seen.Add(item))
                return AgentToolInvocationResult.Failure(PermissionDenied, AgentAuditDecisionReason.ValidationRejected);
            var scope = name == ListDatabasesToolName
                ? AgentNamespaceScope.ForDatabase(connectionId, item)
                : AgentNamespaceScope.ForCollection(connectionId, database!, item);
            AgentPermissionDecision decision;
            try
            {
                decision = await lifetime.AwaitWithCancellationAsync(permissions.EvaluateAsync(
                    new AgentPermissionRequest(principal, AgentPermission.ReadMetadata, AgentToolRisk.ReadOnly,
                        scope, policy.Revision, profile.IsReadOnly, context, generationId, destination, outputScope),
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
            {
                if (decision.Reason == AgentPermissionDenialReason.MissingGrant) continue;
                return AgentToolInvocationResult.Failure(PermissionDenied, MapDenialReason(decision.Reason));
            }
            allowed.Add(item);
        }

        // The offset indexes authorized names, not the server's untrusted/unfiltered list.
        allowed.Sort(StringComparer.Ordinal);
        var page = allowed.Skip(skip).Take(MaximumConnections).ToArray();
        var truncated = allowed.Count > skip + page.Length;

        if (await readPolicy.RevalidateMetadataProfileAsync(profile, cancellationToken).ConfigureAwait(false) is { } failure)
            return AgentToolInvocationResult.Failure(PermissionDenied, failure);
        var finalLoad = await readPolicy.LoadCurrentPolicyAsync(principal, cancellationToken).ConfigureAwait(false);
        if (finalLoad.Policy is null)
            return AgentToolInvocationResult.Failure(PermissionDenied, finalLoad.DenialReason);
        if (finalLoad.Policy.Revision != policy.Revision)
            return AgentToolInvocationResult.Failure(PermissionDenied, AgentAuditDecisionReason.PolicyRevisionMismatch);
        var json = JsonSerializer.Serialize(new NamesResponse(page, truncated), SerializerOptions);
        if (Utf8ByteCount(json) > MaximumOutputBytes) return AgentToolInvocationResult.Failure(ResultTooLarge);
        cancellationToken.ThrowIfCancellationRequested();
        return AgentToolInvocationResult.Success(json, profile);
    }

    internal static bool TryParseMetadataArguments(string name, string? json, out Guid connectionId, out string? database, out int skip)
    {
        connectionId = Guid.Empty;
        database = null;
        skip = 0;
        if (name == ListConnectionsToolName) return IsClosedEmptyObject(json);
        if (json is null || Utf8ByteCount(json) > MaximumInputBytes) return false;
        try
        {
            using var document = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 8 });
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return false;
            var count = 0;
            var hasSkip = false;
            foreach (var property in root.EnumerateObject())
            {
                count++;
                if (property.NameEquals("connectionId") && property.Value.ValueKind == JsonValueKind.String &&
                    Guid.TryParseExact(property.Value.GetString(), "D", out var parsed) && parsed != Guid.Empty)
                    connectionId = parsed;
                else if (name == ListCollectionsToolName && property.NameEquals("database") &&
                    property.Value.ValueKind == JsonValueKind.String && IsSafeMetadataName(property.Value.GetString()))
                    database = property.Value.GetString();
                else if (property.NameEquals("skip") && !hasSkip &&
                    property.Value.ValueKind == JsonValueKind.Number && property.Value.TryGetInt32(out var parsedSkip) &&
                    parsedSkip is >= 0 and <= 10_000)
                {
                    skip = parsedSkip;
                    hasSkip = true;
                }
                else return false;
            }
            return connectionId != Guid.Empty &&
                (name == ListDatabasesToolName && count == 1 + (hasSkip ? 1 : 0) ||
                 name == ListCollectionsToolName && count == 2 + (hasSkip ? 1 : 0) && database is not null);
        }
        catch (JsonException) { return false; }
    }

    private async Task<AgentToolInvocationResult> InvokeIndexesAsync(
        AgentPrincipal? principal, AgentInvocationContext? context, AgentOutputDestination? destination,
        AgentOutputDataScope? outputScope, string name, string? argumentsJson, CancellationToken cancellationToken)
    {
        if (!TryParseGetIndexesArguments(argumentsJson, out var connectionId, out var database, out var collection))
            return AgentToolInvocationResult.Failure(InvalidArguments);
        if (principal is null || !IsCompleteInvocationContext(context) || destination is null ||
            !IsValidDestination(destination, context!) || outputScope != AgentOutputDataScope.Metadata ||
            indexes is null)
            return AgentToolInvocationResult.Failure(PermissionDenied);

        var initialLoad = await readPolicy.LoadCurrentPolicyAsync(principal, cancellationToken).ConfigureAwait(false);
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
            // A stable profile generation does not pin values resolved from ENV or a vault at dispatch.
            if (HasDynamicMongoTarget(profile))
                return AgentToolInvocationResult.Failure(PermissionDenied, AgentAuditDecisionReason.ValidationRejected);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch
        {
            cancellationToken.ThrowIfCancellationRequested();
            return AgentToolInvocationResult.Failure(PermissionDenied, AgentAuditDecisionReason.ExecutionFailed);
        }

        var scope = AgentNamespaceScope.ForCollection(connectionId, database!, collection!);
        AgentPermissionDecision decision;
        try
        {
            decision = await lifetime.AwaitWithCancellationAsync(permissions.EvaluateAsync(
                new AgentPermissionRequest(principal, AgentPermission.ReadMetadata, AgentToolRisk.ReadOnly,
                    scope, policy.Revision, profile.IsReadOnly, context, profile.SourceGenerationId!.Value,
                    destination, outputScope), cancellationToken), cancellationToken).ConfigureAwait(false);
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

        if (await readPolicy.RevalidateMetadataProfileAsync(profile, cancellationToken).ConfigureAwait(false) is { } preflightFailure)
            return AgentToolInvocationResult.Failure(PermissionDenied, preflightFailure);
        var beforeRead = await readPolicy.LoadCurrentPolicyAsync(principal, cancellationToken).ConfigureAwait(false);
        if (beforeRead.Policy is null)
            return AgentToolInvocationResult.Failure(PermissionDenied, beforeRead.DenialReason);
        if (beforeRead.Policy.Revision != policy.Revision)
            return AgentToolInvocationResult.Failure(PermissionDenied, AgentAuditDecisionReason.PolicyRevisionMismatch);

        if (name == GetSearchIndexesToolName)
        {
            AgentMongoSearchIndexPage searchPage;
            try
            {
                searchPage = await lifetime.AwaitWithCancellationAsync(indexes.GetSearchIndexesAsync(profile, database!, collection!,
                    executionTimeout, cancellationToken), cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
            catch
            {
                return AgentToolInvocationResult.Failure(PermissionDenied, AgentAuditDecisionReason.ExecutionFailed);
            }
            if (searchPage is null || !searchPage.TargetVerified || searchPage.Indexes is null || searchPage.Indexes.Count > 200 ||
                searchPage.Indexes.Any(index => index is null || !IsSafeIndexName(index.Name) ||
                    !IsSafeIndexName(index.Type) || !IsSafeIndexName(index.Status) || index.FieldPaths is null ||
                    index.FieldPaths.Count > 200 || index.FieldPaths.Any(field => !IsSafeIndexName(field))))
                return AgentToolInvocationResult.Failure(PermissionDenied, AgentAuditDecisionReason.ValidationRejected);
            var searchJson = JsonSerializer.Serialize(new { indexes = searchPage.Indexes, truncated = searchPage.Truncated }, SerializerOptions);
            if (Utf8ByteCount(searchJson) > MaximumOutputBytes) return AgentToolInvocationResult.Failure(ResultTooLarge);
            return AgentToolInvocationResult.Success(searchJson, profile);
        }

        AgentMongoIndexPage page;
        try
        {
            page = await lifetime.AwaitWithCancellationAsync(indexes.GetIndexesAsync(profile, database!, collection!,
                executionTimeout, cancellationToken), cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch
        {
            cancellationToken.ThrowIfCancellationRequested();
            return AgentToolInvocationResult.Failure(PermissionDenied, AgentAuditDecisionReason.ExecutionFailed);
        }
        if (page is null || !page.TargetVerified || page.Indexes is null || page.Indexes.Count > 200)
            return AgentToolInvocationResult.Failure(PermissionDenied, AgentAuditDecisionReason.ValidationRejected);

        var selected = new List<AgentMongoIndexSummary>(page.Indexes.Count);
        var truncated = page.Truncated;
        foreach (var index in page.Indexes)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (index is null || !IsSafeIndexName(index.Name) || index.KeyFields is null ||
                index.KeyFields.Count is < 1 or > 32 || index.KeyFields.Any(field => !IsSafeIndexName(field)) ||
                index.KeyDirections is { } directions && (directions.Count != index.KeyFields.Count ||
                    directions.Any(direction => direction is not { Length: > 0 and <= 32 } ||
                        !direction.All(static c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_'))) ||
                index.TtlSeconds is < 0 ||
                index.PartialFilterFields is { } partial && (partial.Count > 32 || partial.Any(field => !IsSafeIndexName(field))))
                return AgentToolInvocationResult.Failure(PermissionDenied, AgentAuditDecisionReason.ValidationRejected);
            var candidate = new IndexesResponse([.. selected, index], true, "OutputLimit");
            if (JsonSerializer.SerializeToUtf8Bytes(candidate, SerializerOptions).Length > MaximumOutputBytes)
            {
                if (selected.Count == 0) return AgentToolInvocationResult.Failure(ResultTooLarge);
                truncated = true;
                break;
            }
            selected.Add(index);
        }

        if (await readPolicy.RevalidateMetadataProfileAsync(profile, cancellationToken).ConfigureAwait(false) is { } outputFailure)
            return AgentToolInvocationResult.Failure(PermissionDenied, outputFailure);
        var finalLoad = await readPolicy.LoadCurrentPolicyAsync(principal, cancellationToken).ConfigureAwait(false);
        if (finalLoad.Policy is null)
            return AgentToolInvocationResult.Failure(PermissionDenied, finalLoad.DenialReason);
        if (finalLoad.Policy.Revision != policy.Revision)
            return AgentToolInvocationResult.Failure(PermissionDenied, AgentAuditDecisionReason.PolicyRevisionMismatch);

        var json = JsonSerializer.Serialize(new IndexesResponse(selected, truncated,
            truncated && !page.Truncated ? "OutputLimit" : null), SerializerOptions);
        if (Utf8ByteCount(json) > MaximumOutputBytes) return AgentToolInvocationResult.Failure(ResultTooLarge);
        cancellationToken.ThrowIfCancellationRequested();
        return AgentToolInvocationResult.Success(json, profile);
    }

    internal static bool TryParseGetIndexesArguments(string? json, out Guid connectionId,
        out string? database, out string? collection)
    {
        connectionId = Guid.Empty;
        database = null;
        collection = null;
        if (json is null || Utf8ByteCount(json) > MaximumInputBytes) return false;
        try
        {
            using var document = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 8 });
            if (document.RootElement.ValueKind != JsonValueKind.Object) return false;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var property in document.RootElement.EnumerateObject())
            {
                if (!seen.Add(property.Name)) return false;
                switch (property.Name)
                {
                    case "connectionId" when property.Value.ValueKind == JsonValueKind.String &&
                        Guid.TryParseExact(property.Value.GetString(), "D", out var parsed) && parsed != Guid.Empty:
                        connectionId = parsed;
                        break;
                    case "database" when property.Value.ValueKind == JsonValueKind.String &&
                        IsSafeMetadataName(property.Value.GetString()):
                        database = property.Value.GetString();
                        break;
                    case "collection" when property.Value.ValueKind == JsonValueKind.String &&
                        IsSafeMetadataName(property.Value.GetString()):
                        collection = property.Value.GetString();
                        break;
                    default: return false;
                }
            }
            return connectionId != Guid.Empty && database is not null && collection is not null;
        }
        catch (JsonException) { return false; }
    }

    private static bool IsSafeIndexName(string? value)
    {
        if (value is not { Length: > 0 and <= 1_024 } || Utf8ByteCount(value) > 1_024 ||
            value.Any(char.IsControl)) return false;
        var remaining = value.AsSpan();
        while (!remaining.IsEmpty)
        {
            if (Rune.DecodeFromUtf16(remaining, out _, out var consumed) != OperationStatus.Done) return false;
            remaining = remaining[consumed..];
        }
        return true;
    }
}
