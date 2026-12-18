using System.Buffers;
using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using static EsilvaSoft.KapibaraStudio.Application.Agents.AgentToolRegistry;
using static EsilvaSoft.KapibaraStudio.Application.Agents.AgentToolValidation;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

internal sealed class AgentToolReadPolicy(
    IConnectionProfileRepository profileRepository, IAgentAuthorizationPolicyProvider policies, IAgentPermissionEvaluator permissions,
    AgentToolCatalog catalog, AgentToolSessionGate session, AgentToolExecution lifetime)
{
    // A read has already happened here. This gate controls release of its buffered result; it
    // never retries the MongoDB operation. The transport must apply its own final gate as well.
    internal async Task<AgentToolInvocationResult?> RevalidateReleaseAsync(
        AgentToolInvocationResult result, AgentPrincipal principal, AgentInvocationContext context,
        AgentOutputDestination destination, AgentOutputDataScope? outputScope,
        string name, string? argumentsJson, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (name is GetQueryResultsToolName or GetQueryDiagnosticsToolName)
            return result.ReleaseWorkspaceContext is { } queryWorkspace
                ? await ValidateQuerySnapshotReleaseAsync(principal, context, destination, outputScope, name,
                    queryWorkspace, cancellationToken).ConfigureAwait(false)
                : AgentToolInvocationResult.Failure(PermissionDenied, AgentAuditDecisionReason.ValidationRejected);
        // Per-session tools without a MongoDB namespace: only the channel and the turn plan can change.
        if (name == GetWorkspaceContextToolName)
        {
            if (result.ReleaseWorkspaceContext is not { } snapshot)
                return AgentToolInvocationResult.Failure(PermissionDenied, AgentAuditDecisionReason.ValidationRejected);
            var sessionDenial = await session.RevalidateSessionReleaseAsync(principal, context, destination, outputScope,
                name, cancellationToken).ConfigureAwait(false);
            if (sessionDenial is not null) return sessionDenial;
            return session.IsCurrentWorkspaceSnapshot(principal, context, snapshot)
                ? null
                : AgentToolInvocationResult.Failure(PermissionDenied, AgentAuditDecisionReason.ValidationRejected);
        }
        if (name is ProposeFileEditToolName or ReadWorkspaceFileToolName)
            return await session.RevalidateSessionReleaseAsync(principal, context, destination, outputScope, name, cancellationToken)
                .ConfigureAwait(false);
        if (catalog.SessionScopeOf(principal) is { } sessionScope && !sessionScope.Exposes(name))
            return AgentToolInvocationResult.Failure(PermissionDenied, AgentAuditDecisionReason.PermissionMissing);
        if (result.ReleaseProfiles is null || result.StructuredContentJson is null ||
            outputScope is null || !IsCompleteInvocationContext(context) ||
            !IsValidDestination(destination, context) || catalog.FindDescriptorForInvocation(principal, context, name) is not { } descriptor)
            return AgentToolInvocationResult.Failure(PermissionDenied, AgentAuditDecisionReason.ValidationRejected);
        if (await lifetime.CheckPrincipalCurrentAsync(principal, cancellationToken).ConfigureAwait(false) is { } channelDenial)
            return channelDenial;

        var policyLoad = await LoadCurrentPolicyAsync(principal, cancellationToken).ConfigureAwait(false);
        if (policyLoad.Policy is null)
            return AgentToolInvocationResult.Failure(PermissionDenied, policyLoad.DenialReason);
        var policy = policyLoad.Policy;

        IReadOnlyList<ConnectionProfile> currentProfiles;
        try
        {
            currentProfiles = await lifetime.AwaitWithCancellationAsync(profileRepository.GetAllAsync(cancellationToken), cancellationToken)
                .ConfigureAwait(false);
            if (currentProfiles is null) throw new InvalidDataException();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch
        {
            cancellationToken.ThrowIfCancellationRequested();
            return AgentToolInvocationResult.Failure(PermissionDenied, AgentAuditDecisionReason.ExecutionFailed);
        }

        var expected = result.ReleaseProfiles;
        foreach (var original in expected)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var matches = currentProfiles.Where(item => item?.Id == original.Id).Take(2).ToArray();
            var sameProfile = name == ListConnectionsToolName
                ? matches.Length == 1 && matches[0]?.SourceGenerationId == original.SourceGenerationId &&
                  string.Equals(matches[0]?.Name, original.Name, StringComparison.Ordinal) &&
                  matches[0]?.IsReadOnly == original.IsReadOnly
                : matches.Length == 1 && matches[0] == original;
            if (!sameProfile ||
                original.SourceGenerationId is not { } generation || generation == Guid.Empty ||
                (name != ListConnectionsToolName && HasDynamicMongoTarget(original)))
                return AgentToolInvocationResult.Failure(PermissionDenied, AgentAuditDecisionReason.ValidationRejected);
        }

        IReadOnlyList<AgentNamespaceScope> scopes;
        try
        {
            using var output = JsonDocument.Parse(result.StructuredContentJson);
            if (name == ListConnectionsToolName)
            {
                scopes = expected.Select(profile => AgentNamespaceScope.ForConnection(profile.Id)).ToArray();
            }
            else if (name is ListDatabasesToolName or ListCollectionsToolName)
            {
                using var input = JsonDocument.Parse(argumentsJson!);
                var connectionId = input.RootElement.GetProperty("connectionId").GetGuid();
                var database = name == ListCollectionsToolName
                    ? input.RootElement.GetProperty("database").GetString() : null;
                scopes = output.RootElement.GetProperty("names").EnumerateArray()
                    .Select(item => name == ListDatabasesToolName
                        ? AgentNamespaceScope.ForDatabase(connectionId, item.GetString()!)
                        : AgentNamespaceScope.ForCollection(connectionId, database!, item.GetString()!))
                    .ToArray();
            }
            else
            {
                using var input = JsonDocument.Parse(argumentsJson!);
                scopes = [AgentNamespaceScope.ForCollection(
                    input.RootElement.GetProperty("connectionId").GetGuid(),
                    input.RootElement.GetProperty("database").GetString()!,
                    input.RootElement.GetProperty("collection").GetString()!)];
            }
        }
        catch
        {
            cancellationToken.ThrowIfCancellationRequested();
            return AgentToolInvocationResult.Failure(PermissionDenied, AgentAuditDecisionReason.ValidationRejected);
        }

        if (name != ListConnectionsToolName &&
            (expected.Count != 1 || scopes.Any(scope => scope.ConnectionId != expected[0].Id)))
            return AgentToolInvocationResult.Failure(PermissionDenied, AgentAuditDecisionReason.ValidationRejected);
        foreach (var scope in scopes)
        {
            var profile = name == ListConnectionsToolName
                ? expected.Single(item => item.Id == scope.ConnectionId) : expected[0];
            foreach (var permission in descriptor.RequiredPermissions)
            {
                AgentPermissionDecision decision;
                try
                {
                    decision = await lifetime.AwaitWithCancellationAsync(permissions.EvaluateAsync(
                        new AgentPermissionRequest(principal, permission, AgentToolRisk.ReadOnly, scope,
                            policy.Revision, profile.IsReadOnly, context, profile.SourceGenerationId,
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
            }
        }
        // Evaluators may reload policy asynchronously. Recheck the revision after the last grant.
        var finalPolicy = await LoadCurrentPolicyAsync(principal, cancellationToken).ConfigureAwait(false);
        if (finalPolicy.Policy is null)
            return AgentToolInvocationResult.Failure(PermissionDenied, finalPolicy.DenialReason);
        if (finalPolicy.Policy.Revision != policy.Revision)
            return AgentToolInvocationResult.Failure(PermissionDenied, AgentAuditDecisionReason.PolicyRevisionMismatch);
        cancellationToken.ThrowIfCancellationRequested();
        return null;
    }

    internal async Task<AgentToolInvocationResult?> ValidateQuerySnapshotReleaseAsync(AgentPrincipal principal,
        AgentInvocationContext context, AgentOutputDestination destination, AgentOutputDataScope? outputScope,
        string name, AgentWorkspaceContext workspace, CancellationToken cancellationToken)
    {
        if (await session.RevalidateSessionReleaseAsync(principal, context, destination, outputScope, name, cancellationToken)
                .ConfigureAwait(false) is { } sessionDenial)
            return sessionDenial;
        if (!session.IsCurrentWorkspaceSnapshot(principal, context, workspace) ||
            !session.IsSessionCallBound(principal, context, destination, outputScope, name, out var scope) ||
            scope.Permissions?.DataSending.MongoDocuments != true)
            return AgentToolInvocationResult.Failure(PermissionDenied);
        var load = await LoadCurrentPolicyAsync(principal, cancellationToken).ConfigureAwait(false);
        if (load.Policy is null) return AgentToolInvocationResult.Failure(PermissionDenied, load.DenialReason);
        var execution = workspace.QueryExecution;
        if (execution is null) return null; // No query is started to fill an absent snapshot.
        if (execution.ExecutionId == Guid.Empty || execution.TabId != workspace.TabId || execution.Origins.Count == 0)
            return AgentToolInvocationResult.Failure(PermissionDenied, AgentAuditDecisionReason.ValidationRejected);
        var profiles = await lifetime.AwaitWithCancellationAsync(profileRepository.GetAllAsync(cancellationToken), cancellationToken)
            .ConfigureAwait(false);
        var origins = execution.Origins.Concat(execution.Results.Select(static result => result.Origin)).Distinct().ToArray();
        foreach (var origin in origins)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var matches = profiles.Where(profile => profile.Id == origin.ConnectionId).Take(2).ToArray();
            if (!scope.AllowsConnection(origin.ConnectionId) ||
                scope.Permissions.ConnectionScope == AgentConnectionScope.Selected &&
                scope.Permissions.SelectedConnectionIds?.Contains(origin.ConnectionId) != true ||
                origin.ConnectionId == Guid.Empty || origin.SourceGenerationId is null ||
                origin.SourceGenerationId == Guid.Empty || matches.Length != 1 ||
                matches[0].SourceGenerationId != origin.SourceGenerationId ||
                origin.Database is not null && !IsSafeMetadataName(origin.Database) ||
                origin.Collection is not null && (origin.Database is null || !IsSafeMetadataName(origin.Collection)))
                return AgentToolInvocationResult.Failure(PermissionDenied, AgentAuditDecisionReason.ValidationRejected);
            var namespaceScope = origin.Collection is not null
                ? AgentNamespaceScope.ForCollection(origin.ConnectionId, origin.Database!, origin.Collection)
                : origin.Database is not null ? AgentNamespaceScope.ForDatabase(origin.ConnectionId, origin.Database)
                : AgentNamespaceScope.ForConnection(origin.ConnectionId);
            foreach (var permission in name == GetQueryDiagnosticsToolName
                         ? new[] { AgentPermission.ReadDocuments, AgentPermission.ReadDiagnostics }
                         : new[] { AgentPermission.ReadDocuments })
            {
                var decision = await lifetime.AwaitWithCancellationAsync(permissions.EvaluateAsync(new AgentPermissionRequest(
                    principal, permission, AgentToolRisk.ReadOnly, namespaceScope, load.Policy.Revision,
                    matches[0].IsReadOnly, context, origin.SourceGenerationId, destination, outputScope), cancellationToken),
                    cancellationToken).ConfigureAwait(false);
                if (decision.PolicyRevision != load.Policy.Revision)
                    return AgentToolInvocationResult.Failure(PermissionDenied, AgentAuditDecisionReason.PolicyRevisionMismatch);
                if (!decision.IsAllowed)
                    return AgentToolInvocationResult.Failure(PermissionDenied, MapDenialReason(decision.Reason));
            }
        }
        // Evaluating grants may suspend while a connection is edited/deleted. Verify generations again after
        // the last evaluator await, including the final release that follows durable outcome persistence.
        var currentProfiles = await lifetime.AwaitWithCancellationAsync(profileRepository.GetAllAsync(cancellationToken), cancellationToken)
            .ConfigureAwait(false);
        foreach (var origin in origins)
        {
            var matches = currentProfiles.Where(profile => profile.Id == origin.ConnectionId).Take(2).ToArray();
            if (matches.Length != 1 || matches[0].SourceGenerationId != origin.SourceGenerationId)
                return AgentToolInvocationResult.Failure(PermissionDenied, AgentAuditDecisionReason.ValidationRejected);
        }
        var final = await LoadCurrentPolicyAsync(principal, cancellationToken).ConfigureAwait(false);
        return final.Policy is not null && final.Policy.Revision == load.Policy.Revision &&
               session.IsCurrentWorkspaceSnapshot(principal, context, workspace) &&
               session.IsSessionCallBound(principal, context, destination, outputScope, name, out var currentScope) &&
               currentScope.Permissions?.DataSending.MongoDocuments == true &&
               origins.All(origin => currentScope.AllowsConnection(origin.ConnectionId) &&
                   (currentScope.Permissions.ConnectionScope != AgentConnectionScope.Selected ||
                    currentScope.Permissions.SelectedConnectionIds?.Contains(origin.ConnectionId) == true))
            ? null : AgentToolInvocationResult.Failure(PermissionDenied, AgentAuditDecisionReason.PolicyRevisionMismatch);
    }

    internal async Task<AgentAuditDecisionReason?> RevalidateMetadataProfileAsync(
        ConnectionProfile expected, CancellationToken cancellationToken)
    {
        try
        {
            var profiles = await lifetime.AwaitWithCancellationAsync(profileRepository.GetAllAsync(cancellationToken), cancellationToken)
                .ConfigureAwait(false);
            if (profiles is null) return AgentAuditDecisionReason.ExecutionFailed;
            var matching = profiles.Where(item => item?.Id == expected.Id).Take(2).ToArray();
            return matching.Length == 1 && matching[0] == expected
                ? null : AgentAuditDecisionReason.ValidationRejected;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch
        {
            cancellationToken.ThrowIfCancellationRequested();
            return AgentAuditDecisionReason.ExecutionFailed;
        }
    }

    internal async Task<AgentAuditDecisionReason?> RevalidateProfilesAsync(
        IReadOnlyDictionary<Guid, AuthorizedConnectionSnapshot> expected,
        CancellationToken cancellationToken, Func<Guid, bool>? inScope = null)
    {
        try
        {
            var current = await lifetime.AwaitWithCancellationAsync(profileRepository.GetAllAsync(cancellationToken), cancellationToken)
                .ConfigureAwait(false);
            if (current is null) return AgentAuditDecisionReason.ExecutionFailed;
            var remaining = new HashSet<Guid>(expected.Keys);
            foreach (var profile in current)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (profile is not null && profile.Id != Guid.Empty && inScope?.Invoke(profile.Id) == false &&
                    !expected.ContainsKey(profile.Id)) continue;
                if (profile is null || profile.Id == Guid.Empty ||
                    profile.SourceGenerationId is not Guid generationId || generationId == Guid.Empty ||
                    !IsValidProfileName(profile.Name))
                    return AgentAuditDecisionReason.ValidationRejected;
                if (!expected.TryGetValue(profile.Id, out var snapshot)) continue;
                if (!remaining.Remove(profile.Id) || generationId != snapshot.SourceGenerationId ||
                    !string.Equals(profile.Name, snapshot.OriginalName, StringComparison.Ordinal) ||
                    profile.IsReadOnly != snapshot.Summary.ReadOnly)
                    return AgentAuditDecisionReason.ValidationRejected;
            }
            cancellationToken.ThrowIfCancellationRequested();
            return remaining.Count == 0 ? null : AgentAuditDecisionReason.ValidationRejected;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch
        {
            cancellationToken.ThrowIfCancellationRequested();
            return AgentAuditDecisionReason.ExecutionFailed;
        }
    }

    internal static bool IsSafeMetadataName(string? name)
    {
        if (name is not { Length: > 0 and <= 255 } || Utf8ByteCount(name) > 255 ||
            string.IsNullOrWhiteSpace(name) || name != name.Trim() ||
            name.Any(c => char.IsControl(c) || c is '/' or '\\' or '@')) return false;
        var remaining = name.AsSpan();
        while (!remaining.IsEmpty)
        {
            if (Rune.DecodeFromUtf16(remaining, out _, out var consumed) != OperationStatus.Done) return false;
            remaining = remaining[consumed..];
        }
        return true;
    }

    internal static bool IsValidProfileName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Any(char.IsControl)) return false;
        var remaining = name.AsSpan();
        while (!remaining.IsEmpty)
        {
            if (Rune.DecodeFromUtf16(remaining, out _, out var consumed) != OperationStatus.Done) return false;
            remaining = remaining[consumed..];
        }
        return true;
    }

    // A profile generation pins the template, not values resolved from ENV or the vault.
    // Reads that dispatch to MongoDB require a stable target for their namespace grant.
    internal static bool HasDynamicMongoTarget(ConnectionProfile profile) =>
        profile.ConnectionString.Contains("${", StringComparison.Ordinal) ||
        profile.ConnectionString.Contains("ENV.get(", StringComparison.OrdinalIgnoreCase) ||
        profile.TargetHost?.Contains("${", StringComparison.Ordinal) == true ||
        profile.TargetHost?.Contains("ENV.get(", StringComparison.OrdinalIgnoreCase) == true;

    internal static AgentAuditDecisionReason MapDenialReason(AgentPermissionDenialReason reason) => reason switch
    {
        AgentPermissionDenialReason.PolicyUnavailable or AgentPermissionDenialReason.InvalidPolicy =>
            AgentAuditDecisionReason.PolicyUnavailable,
        AgentPermissionDenialReason.PolicyRevisionMismatch or AgentPermissionDenialReason.InvalidPolicyRevision =>
            AgentAuditDecisionReason.PolicyRevisionMismatch,
        _ => AgentAuditDecisionReason.PermissionMissing
    };

    internal async Task<PolicyLoadResult> LoadCurrentPolicyAsync(AgentPrincipal principal, CancellationToken cancellationToken)
    {
        AgentAuthorizationPolicySnapshot? policy;
        try
        {
            policy = await lifetime.AwaitWithCancellationAsync(policies.LoadAsync(principal.Id, cancellationToken), cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch
        {
            cancellationToken.ThrowIfCancellationRequested();
            return new(null, AgentAuditDecisionReason.PolicyUnavailable);
        }

        cancellationToken.ThrowIfCancellationRequested();
        if (policy is null) return new(null, AgentAuditDecisionReason.PolicyMissing);
        if (!policy.IsValid || policy.PrincipalId != principal.Id)
            return new(null, AgentAuditDecisionReason.PolicyUnavailable);
        if (policy.Revision != principal.PolicyRevision)
            return new(null, AgentAuditDecisionReason.PolicyRevisionMismatch);
        return new(policy, AgentAuditDecisionReason.PolicyAllowed);
    }
}
