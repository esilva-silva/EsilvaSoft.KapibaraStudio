using System.Collections.Concurrent;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

[TestFixture]
public sealed class AgentToolRegistryGateTestsAfterApproval
{
    private const string Marker = "synthetic_document_value";
    private static readonly string[] RemovedTools =
    [
        "mongo_find", "mongo_count", "mongo_distinct", "mongo_explain", "mongo_find_one", "get_document",
        "sample_documents", "get_collection_schema", "insert_one", "update_one", "delete_one", "create_index", "drop_index"
    ];

    [Test]
    public async Task MetadataApprovalNeverOpensDocumentOrWriteToolsInTheSameTurnEvenAfterRevocation()
    {
        using var rig = new AgentSessionToolsTestRig(AgentOperationMode.AskConfirmations);
        var prompt = rig.Confirmation!;
        prompt.Answer = static (_, _) => Task.FromResult(AgentToolConfirmationDecision.ApprovedThisSession);
        var calls = new ConcurrentQueue<string>();
        var registry = new AgentToolRegistry(rig.Profiles, rig.Policies, new AgentPermissionEvaluator(rig.Policies), rig.Audit,
            metadata: AgentMongoSourceSentinel.Observe<IMongoMetadataSource>(calls),
            schemaSamplingConsent: AgentMongoSourceSentinel.Observe<IAgentSchemaSamplingConsentProvider>(calls),
            find: AgentMongoSourceSentinel.Observe<IAgentMongoFindSource>(calls),
            count: AgentMongoSourceSentinel.Observe<IAgentMongoCountSource>(calls),
            distinct: AgentMongoSourceSentinel.Observe<IAgentMongoDistinctSource>(calls),
            indexes: AgentMongoSourceSentinel.Observe<IAgentMongoIndexSource>(calls),
            explain: AgentMongoSourceSentinel.Observe<IAgentMongoExplainSource>(calls),
            write: AgentMongoSourceSentinel.Observe<IAgentMongoWriteSource>(calls),
            writeApprovals: AgentMongoSourceSentinel.Observe<IAgentWriteApprovalAuthority>(calls),
            exposure: AgentToolExposure.Through(AgentToolExposureStage.Metadata), principalAuthority: rig.Authority,
            sessionTools: new AgentSessionToolPorts(rig.Sessions) { ConfirmationPrompt = prompt });
        var context = new AgentInvocationContext(AgentBrokerProtocol.McpProviderId, rig.ChannelId, rig.ChannelId, Guid.NewGuid());
        var destination = AgentSessionToolsTestRig.Destination;
        var input = new { connectionId = rig.Profile.Id };
        var metadata = JsonSerializer.Serialize(input);
        var approval = JsonSerializer.Serialize(new { tool_name = "mcp__kapibarastudio__list_databases", input });
        var prohibited = JsonSerializer.Serialize(new { connectionId = rig.Profile.Id, marker = Marker });

        AssertDenied(await registry.InvokeAsync(null, context, destination, AgentOutputDataScope.Metadata,
            "list_databases", metadata));
        Assert.That(calls, Is.Empty);

        await ApproveMetadataAsync();
        await AssertRemovedToolsBlockedAsync();
        var allowed = await ReadAsync(AgentOutputDataScope.Metadata);
        Assert.That(allowed.Succeeded, Is.True, allowed.ErrorCode);
        Assert.That(allowed.StructuredContentJson, Does.Contain(AgentMongoSourceSentinel.DatabaseName));
        Assert.That(allowed.StructuredContentJson, Does.Not.Contain(AgentSessionToolsTestRig.UriCanary));
        Assert.That(rig.Audit.Events.Last().Outcome, Is.EqualTo(AgentAuditOutcome.Succeeded));

        await ApproveMetadataAsync();
        AssertDenied(await ReadAsync(AgentOutputDataScope.DocumentValues));
        Assert.That(rig.Audit.Events.Last().Outcome, Is.EqualTo(AgentAuditOutcome.Denied));

        // Revogar apenas a conexão de destino, preservando o canal e a confirmação de sessão.
        await ApproveMetadataAsync();
        rig.Policies.Set(rig.PrincipalId, 2, rig.GrantsFor(rig.Other));
        var checks = rig.Authority.Checks;
        AssertDenied(await ReadAsync(AgentOutputDataScope.Metadata));
        Assert.That(rig.Authority.Checks, Is.GreaterThan(checks));
        Assert.That(rig.Audit.Events.Last().Outcome, Is.EqualTo(AgentAuditOutcome.Denied));
        await AssertRemovedToolsBlockedAsync();

        Assert.That(prompt.Requests.Single().Category, Is.EqualTo(AgentConfirmationCategories.MongoMetadataRead));
        Assert.That(calls.Single(), Is.EqualTo(nameof(IMongoMetadataSource.ListDatabaseNamesBoundedAsync)));
        Assert.That(rig.Audit.Events.Select(entry => entry.TurnId), Is.All.EqualTo(context.TurnId));
        var audit = JsonSerializer.Serialize(rig.Audit.Events);
        Assert.That(audit, Does.Not.Contain(Marker).And.Not.Contain(AgentMongoSourceSentinel.DatabaseName)
            .And.Not.Contain(AgentSessionToolsTestRig.UriCanary));

        Task<AgentToolInvocationResult> ReadAsync(AgentOutputDataScope scope) =>
            registry.InvokeAsync(rig.Principal, context, destination, scope, "list_databases", metadata);

        async Task ApproveMetadataAsync()
        {
            var decision = await registry.InvokeAsync(rig.Principal, context, destination,
                AgentOutputDataScope.Metadata, "approve", approval);
            Assert.That(decision.Succeeded, Is.True, decision.ErrorCode);
            using var json = JsonDocument.Parse(decision.StructuredContentJson!);
            Assert.That(json.RootElement.GetProperty("behavior").GetString(), Is.EqualTo("allow"));
            Assert.That(json.RootElement.GetProperty("updatedInput").GetRawText(), Is.EqualTo(metadata));
        }

        async Task AssertRemovedToolsBlockedAsync()
        {
            var before = (calls.Count, prompt.Requests.Count, rig.Audit.Events.Count);
            foreach (var name in RemovedTools)
            {
                var result = await registry.InvokeAsync(rig.Principal, context, destination,
                    AgentOutputDataScope.DocumentValues, name, prohibited);
                Assert.That(result.ErrorCode, Is.EqualTo("UnknownTool"), name);
                Assert.That(result.StructuredContentJson, Is.Null, name);
                Assert.That((calls.Count, prompt.Requests.Count, rig.Audit.Events.Count), Is.EqualTo(before), name);
            }
        }
    }

    private static void AssertDenied(AgentToolInvocationResult result)
    {
        Assert.That(result.ErrorCode, Is.EqualTo("PermissionDenied"));
        Assert.That(result.StructuredContentJson, Is.Null);
    }
}
