using System.Collections.Concurrent;
using System.Text.Json;
using System.Threading.Channels;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Testing;

/// <summary>
/// Runtime + real <see cref="AgentToolRegistry"/> + real <see cref="AgentWriteApprovalCoordinator"/> over a fake write
/// source (lote 10). The provider is a deterministic local script; MongoDB integrity is not simulated here.
/// </summary>
internal sealed class AgentRuntimeWriteRig : IAsyncDisposable
{
    public const string ProviderId = "write-script";
    public static readonly Guid PrincipalId = Guid.Parse("5b0c7c1e-1d0f-4c8e-9a51-6c2f3e4d5a01");
    public static readonly Guid ConnectionId = Guid.Parse("5b0c7c1e-1d0f-4c8e-9a51-6c2f3e4d5a02");
    public static readonly TimeSpan Wait = TimeSpan.FromSeconds(10);

    private readonly List<Guid> _grantedSessions = [];

    public AgentRuntimeWriteRig(
        AgentRuntimeWriteScript script, AgentRuntimeOptions options, bool useBridge = true, IAgentWriteApprovalPrompt? prompt = null,
        TimeSpan? coordinatorTimeout = null, IAgentInteractionAuthority? authority = null,
        IAgentAuditRepository? audit = null)
    {
        Profiles = new MutableProfiles(ConnectionProfile.Create("Escrita", "mongodb://localhost:27017") with
        {
            Id = ConnectionId, SourceGenerationId = Guid.NewGuid(),
        });
        Policies = new MutablePolicyProvider();
        Policies.Set(PrincipalId, 3, []);
        Audit = new ConcurrentMemoryAudit();
        Source = new FakeAgentWriteSource();
        Principals = new TestAgentPrincipalAuthority();
        Bridge = useBridge ? new AgentRuntimeWriteApprovalBridge() : null;
        Coordinator = new AgentWriteApprovalCoordinator(prompt ?? (IAgentWriteApprovalPrompt?)Bridge ?? new ScriptedWritePrompt(),
            approvalTimeout: coordinatorTimeout);
        Registry = new ObservedRegistry(new AgentToolRegistry(Profiles, Policies, new AgentPermissionEvaluator(Policies),
            audit ?? Audit, exposure: AllWrites(), principalAuthority: Principals, write: Source,
            writeApprovals: Coordinator));
        Provider = new AgentRuntimeWriteScriptProvider(script);
        Runtime = new AgentRuntime([Provider],
            authority ?? new AgentWriteApprovalInteractionAuthority(Coordinator, new FailClosedAgentInteractionAuthority()),
            options, Registry, new LocalBindings(Principal), Principals, Bridge);
    }

    public MutableProfiles Profiles { get; }
    public MutablePolicyProvider Policies { get; }
    public ConcurrentMemoryAudit Audit { get; }
    public FakeAgentWriteSource Source { get; }
    public TestAgentPrincipalAuthority Principals { get; }
    public AgentRuntimeWriteApprovalBridge? Bridge { get; }
    public AgentWriteApprovalCoordinator Coordinator { get; }
    public ObservedRegistry Registry { get; }
    public AgentRuntimeWriteScriptProvider Provider { get; }
    public AgentRuntime Runtime { get; }
    public AgentPrincipal Principal { get; } = new(PrincipalId, AgentPrincipalOrigin.Internal, 3);

    /// <summary>Starts a session and grants the write/read permissions for exactly that session.</summary>
    public async Task<AgentSessionId> StartAsync()
    {
        var id = await Runtime.StartSessionAsync(new AgentSessionOptions(ProviderId), CancellationToken.None);
        var session = Guid.ParseExact(id.Value, "N");
        lock (_grantedSessions)
        {
            _grantedSessions.Add(session);
            Policies.Set(PrincipalId, 3, [.. _grantedSessions.SelectMany(Grants)]);
        }

        return id;
    }

    public AgentRuntimeWriteTurnRun Run(AgentSessionId session, string message = "write", CancellationToken cancellationToken = default)
    {
        var turn = AgentTurnId.New();
        return new AgentRuntimeWriteTurnRun(session, turn,
            Runtime.RunTurnAsync(session, new AgentTurnRequest(turn, message, "tab-w", 1), cancellationToken));
    }

    public Task DecideAsync(AgentRuntimeWriteTurnRun run, AgentApprovalId approval, AgentApprovalOutcome outcome) =>
        Runtime.DecideApprovalAsync(new AgentApprovalDecision(run.SessionId, run.TurnId, approval, outcome),
            CancellationToken.None);

    public ValueTask DisposeAsync() => Runtime.DisposeAsync();

    public static string Update(string update = "{\"$set\":{\"v\":2}}") => JsonSerializer.Serialize(new
    {
        connectionId = ConnectionId, database = "app", collection = "items", idEjson = "1", updateEjson = update,
    });

    /// <summary>One write request, then the provider waits for its result and closes with a short message.</summary>
    public static AgentRuntimeWriteScript SingleWrite(AgentToolCallId call, Task? holdAfterResult = null, string tool = "update_one",
        string? arguments = null) =>
        (session, _, token) => SingleWriteScript(session, call, tool, arguments ?? Update(), holdAfterResult, token);

    private static async IAsyncEnumerable<AgentProviderEvent> SingleWriteScript(
        AgentRuntimeWriteScriptSession session, AgentToolCallId call, string tool, string arguments, Task? holdAfterResult,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken token)
    {
        yield return new AgentProviderEvent(AgentEventKind.ToolRequested, ToolCallId: call, ToolName: tool,
            ArgumentsJson: arguments);
        await session.NextResultAsync(token);
        if (holdAfterResult is not null)
        {
            // Keeps the turn active so that late decisions are refused by the approval state, not by a finished turn.
            await holdAfterResult.WaitAsync(token);
        }

        var message = AgentMessageId.New();
        yield return new AgentProviderEvent(AgentEventKind.MessageStarted, MessageId: message);
        yield return new AgentProviderEvent(AgentEventKind.MessageDelta, "ok", MessageId: message);
        yield return new AgentProviderEvent(AgentEventKind.MessageCompleted, MessageId: message);
    }

    private IEnumerable<AgentPermissionGrant> Grants(Guid session)
    {
        var profile = Profiles.Profile;
        foreach (var (permission, scope) in new[]
                 {
                     (AgentPermission.UpdateDocuments, AgentOutputDataScope.DocumentValues),
                     (AgentPermission.InsertDocuments, AgentOutputDataScope.DocumentValues),
                 })
        {
            yield return new AgentPermissionGrant(PrincipalId, AgentInvocationScope.ForSession(session),
                profile.SourceGenerationId!.Value, permission, AgentNamespaceScope.ForCollection(profile.Id, "app", "items"),
                AgentOutputDestination.Local(), scope);
        }
    }

    private static AgentToolExposure AllWrites() =>
        AgentToolExposure.Through(AgentToolExposureStage.UnitaryWrites).WithWriteTools(
            AgentWriteToolRelease.InsertOne | AgentWriteToolRelease.UpdateOne | AgentWriteToolRelease.DeleteOne |
            AgentWriteToolRelease.CreateIndex | AgentWriteToolRelease.DropIndex);
}
