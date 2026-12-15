using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using static EsilvaSoft.KapibaraStudio.Testing.AgentWriteTestDoubles;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

/// <summary>
/// Lote 10 registry side (AC-12, part of AC-19): unitary writes and index tools behind a closed exposure, a durable
/// intent, an operation-bound human approval and a single dispatch. The write source is a fake; integrity against a
/// real MongoDB (atomic precondition, RBAC, concurrency) belongs to the Mongo suite and is not claimed here.
/// </summary>
[TestFixture]
public sealed class AgentToolRegistryWriteTests
{
    private static readonly string[] WriteTools =
        ["insert_one", "update_one", "delete_one", "create_index", "drop_index"];

    private static readonly AgentAuditOutcome[] IntentThenSucceeded = [AgentAuditOutcome.Intent, AgentAuditOutcome.Succeeded];
    private static readonly AgentAuditOutcome[] IntentThenDenied = [AgentAuditOutcome.Intent, AgentAuditOutcome.Denied];
    private static readonly AgentAuditOutcome[] IntentThenUncertain = [AgentAuditOutcome.Intent, AgentAuditOutcome.Uncertain];
    private static readonly AgentAuditOutcome[] IntentOnly = [AgentAuditOutcome.Intent];
    private static readonly string[] OnlyInsert = ["insert_one"];

    [Test]
    public async Task WritesAreClosedByDefaultEvenWithEverythingComposed()
    {
        var fixture = new AgentToolRegistryWriteTestFixture(AgentToolExposure.Through(AgentToolExposureStage.UnitaryWrites).WithWriteTools(
            AgentWriteToolRelease.InsertOne | AgentWriteToolRelease.UpdateOne | AgentWriteToolRelease.DeleteOne |
            AgentWriteToolRelease.CreateIndex | AgentWriteToolRelease.DropIndex));

        var results = new List<AgentToolInvocationResult>();
        foreach (var name in WriteTools) results.Add(await fixture.InvokeAsync(name, Insert("{\"v\":1}")));

        Assert.Multiple(() =>
        {
            Assert.That(fixture.Registry.GetDescriptors().Select(item => item.Name), Has.None.AnyOf(WriteTools));
            Assert.That(WriteTools.Select(fixture.Registry.GetInputSchemaJson), Is.All.Null);
            Assert.That(results.Select(result => result.ErrorCode), Is.All.EqualTo("UnknownTool"));
            Assert.That(fixture.Audit.Events, Is.Empty);
            Assert.That(fixture.Prompt.Prompts, Is.Empty);
            Assert.That(fixture.Source.Reads + fixture.Source.Writes, Is.Zero);
            Assert.That(AgentToolExposure.Through(AgentToolExposureStage.UnitaryWrites).Exposes("insert_one"), Is.False);
        });
        Assert.Throws<InvalidOperationException>(() =>
            AgentToolExposure.Through(AgentToolExposureStage.DerivedReads).WithWriteTools(AgentWriteToolRelease.InsertOne));
    }

    [Test]
    public void WriteWithoutApprovalAuthorityOrSourceIsNotDiscoverable()
    {
        var withoutApprovals = new AgentToolRegistryWriteTestFixture(AllWrites(), composeApprovals: false);
        var withoutSource = new AgentToolRegistryWriteTestFixture(AllWrites(), composeSource: false);

        Assert.That(withoutApprovals.Registry.GetDescriptors().Select(item => item.Name), Has.None.AnyOf(WriteTools));
        Assert.That(withoutSource.Registry.GetDescriptors().Select(item => item.Name), Has.None.AnyOf(WriteTools));
    }

    [Test]
    public void LegacyWriteConfigurationHasNoDescriptorsOrSchemas()
    {
        var registry = new AgentToolRegistryWriteTestFixture(AllWrites()).Registry;
        foreach (var name in WriteTools)
        {
            Assert.That(registry.FindDescriptor(name), Is.Null, name);
            Assert.That(registry.GetInputSchemaJson(name), Is.Null, name);
            Assert.That(registry.GetOutputSchemaJson(name), Is.Null, name);
        }
    }

    private static AgentToolExposure AllWrites() =>
        AgentToolExposure.Through(AgentToolExposureStage.UnitaryWrites).WithWriteTools(
            AgentWriteToolRelease.InsertOne | AgentWriteToolRelease.UpdateOne | AgentWriteToolRelease.DeleteOne |
            AgentWriteToolRelease.CreateIndex | AgentWriteToolRelease.DropIndex);

    internal static AgentInvocationContext Context() => new(null, null, SessionId, TurnId);

    internal static AgentPermissionGrant[] Grants(Guid principalId, ConnectionProfile profile,
        AgentOutputDestination destination, AgentPermission permission,
        AgentOutputDataScope scope = AgentOutputDataScope.DocumentValues) =>
        [new AgentPermissionGrant(principalId, AgentInvocationScope.ForSession(SessionId),
            profile.SourceGenerationId!.Value, permission, AgentNamespaceScope.ForCollection(profile.Id, "app", "items"),
            destination, scope)];

    internal static readonly Guid ConnectionId = Guid.Parse("7a1f0c3e-9999-4e47-8f71-08a1a7e2a1c1");

    private static string Insert(string document) => JsonSerializer.Serialize(new
    {
        connectionId = ConnectionId, database = "app", collection = "items", documentEjson = document
    });

    private static string Update(string id, string update) => JsonSerializer.Serialize(new
    {
        connectionId = ConnectionId, database = "app", collection = "items", idEjson = id, updateEjson = update
    });

    private static string Delete(string id) => JsonSerializer.Serialize(new
    {
        connectionId = ConnectionId, database = "app", collection = "items", idEjson = id
    });

    private static string Index(string keys) => JsonSerializer.Serialize(new
    {
        connectionId = ConnectionId, database = "app", collection = "items", keysEjson = keys
    });

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (!condition())
        {
            if (DateTime.UtcNow > deadline) Assert.Fail("Condição não atingida.");
            await Task.Delay(5);
        }
    }
}