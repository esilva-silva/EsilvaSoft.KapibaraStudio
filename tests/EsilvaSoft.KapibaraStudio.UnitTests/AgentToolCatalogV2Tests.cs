using System.Text.Json;
using System.Text.Json.Nodes;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using NUnit.Framework;
using static EsilvaSoft.KapibaraStudio.Application.Agents.AgentProductToolNames;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

/// <summary>
/// The kapibara-tools-v2 catalog closed for 0.16.0 (docs/MVP/contratos/tools-agentes-v2.md) and its view over the v1
/// turn plan: no v2 tool reaches what the plan does not already allow.
/// </summary>
[TestFixture]
public sealed class AgentToolCatalogV2Tests
{
    private static readonly string[] Closed =
    [
        "describe_target", "find_fields", "list_names", "get_indexes", "summarize_results", "get_results", "get_diagnostics",
        "validate_query", "mongo_reference", "read_file", "propose_file_edit", "create_workspace_file",
    ];

    private static readonly string[] MetadataOnly =
        ["describe_target", "find_fields", "list_names", "get_indexes", "validate_query", "mongo_reference"];

    private static readonly string[] EveryV1Tool = [.. ReadTools, ProposeFileEdit, CreateWorkspaceFile];

    [Test]
    public void TheCatalogHasExactlyTheTwelveDecidedTools() =>
        Assert.That(AgentToolCatalogV2.Tools.Select(tool => tool.Name), Is.EqualTo(Closed));

    [Test]
    public void EverySchemaIsAClosedObjectWithoutConnection()
    {
        foreach (var tool in AgentToolCatalogV2.Tools)
        {
            var schema = JsonNode.Parse(tool.InputSchemaJson)!.AsObject();
            Assert.Multiple(() =>
            {
                Assert.That(schema["type"]!.GetValue<string>(), Is.EqualTo("object"), tool.Name);
                Assert.That(schema["additionalProperties"]!.GetValue<bool>(), Is.False, tool.Name);
                Assert.That(tool.InputSchemaJson, Does.Not.Contain("connection"), tool.Name + ": a conexão é sempre a da aba");
            });
        }
        Assert.That(AgentToolCatalogV2.Find("summarize_results")!.InputSchemaJson, Does.Not.Contain("examples"),
            "summarize_results não envia valores na 0.16.0");
    }

    [Test]
    public void DescriptionsAreShortAndInPortuguese()
    {
        foreach (var tool in AgentToolCatalogV2.Tools)
        {
            Assert.That(tool.Description.Length, Is.InRange(40, 130), tool.Name);
            Assert.That(tool.Description, Does.Not.Contain("Read ").And.Not.Contain("List "), tool.Name);
        }
        Assert.That(AgentToolCatalogV2.DescriptionsVersion, Is.EqualTo("kapibara-tool-descriptions-v4"));
    }

    [Test]
    public void TheWholeCatalogStaysWithinTheEstimatedPromptBudget()
    {
        // The spec asks for about 1,200 tokens with the Ocean 2.0 tokenizer, measured in the KapiLab. Here only the bytes are
        // checked: compact JSON in pt-BR runs at about 3.5 to 4 bytes per token. With the full validation schemas the
        // catalog took 5,387 bytes; the model sees the compact ones.
        var json = LocalAgentPromptBuilder.BuildToolsJson(
            [.. AgentToolCatalogV2.Tools.Select(tool => new LocalAgentToolDefinition(tool.Name, tool.Description, tool.PromptSchemaJson))], keepUnicode: true)!;
        Assert.Multiple(() =>
        {
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(json), Is.LessThanOrEqualTo(4_200), json);
            Assert.That(json, Does.Contain("coleção").And.Not.Contain("\\u00E7"), "acentos sem escape custam menos tokens");
        });
    }

    [Test]
    public void ThePromptSchemaDropsOnlyValidationLimits()
    {
        var results = AgentToolCatalogV2.Find("get_results")!;
        var prompt = JsonNode.Parse(results.PromptSchemaJson)!.AsObject();
        Assert.Multiple(() =>
        {
            Assert.That(results.InputSchemaJson, Does.Contain("\"maxItems\":32").And.Contain("\"maximum\":100000"),
                "a validação mantém os limites");
            Assert.That(results.PromptSchemaJson, Does.Not.Contain("maxLength").And.Not.Contain("additionalProperties").And.Not.Contain("100000"));
            Assert.That(prompt["properties"]!["limit"]!["maximum"]!.GetValue<int>(), Is.EqualTo(100), "faixas pequenas ajudam o modelo");
            Assert.That(prompt["properties"]!.AsObject().Select(pair => pair.Key),
                Is.EqualTo(JsonNode.Parse(results.InputSchemaJson)!["properties"]!.AsObject().Select(pair => pair.Key)));
        });
    }

    [Test]
    public void WithoutV2HandlersThePlanIsAnnouncedAsIs()
    {
        string[] plan = [ListDatabases, GetQueryResults, ProposeFileEdit];
        Assert.That(AgentToolCatalogV2.Announced(plan, static _ => false), Is.EqualTo(plan));
    }

    [Test]
    public void AV2ToolNeedsOneOfItsSourcesInThePlan()
    {
        foreach (var tool in AgentToolCatalogV2.Tools.Where(tool => tool.Sources.Count > 0))
        {
            var without = EveryV1Tool.Except(tool.Sources).ToArray();
            Assert.Multiple(() =>
            {
                Assert.That(AgentToolCatalogV2.Announced(without, static _ => true), Does.Not.Contain(tool.Name),
                    tool.Name + " sem as fontes no plano");
                Assert.That(AgentToolCatalogV2.Announced([tool.Sources[0]], static _ => true), Does.Contain(tool.Name), tool.Name);
            });
        }
    }

    [Test]
    public void EveryAnnouncedToolComesFromThePlanOrReusesItsPermissions()
    {
        // Results off (the default): neither get_results nor summarize_results nor get_diagnostics appear.
        string[] plan = [ListDatabases, ListCollections, GetIndexes, GetCachedSchema, GetWorkspaceContext];
        var announced = AgentToolCatalogV2.Announced(plan, static _ => true);
        Assert.Multiple(() =>
        {
            Assert.That(announced, Is.EquivalentTo(MetadataOnly));
            Assert.That(AgentToolCatalogV2.Announced([], static _ => true), Is.Empty, "a referência estática não aparece sozinha");
        });
    }

    [Test]
    public void AV1ToolStaysUntilItsV2ReplacementIsImplemented()
    {
        string[] plan = [ListConnections, ListDatabases, GetQueryResults, GetQueryDiagnostics];
        var announced = AgentToolCatalogV2.Announced(plan, name => name == "get_results");
        Assert.That(announced, Is.EqualTo(new[] { "get_results", ListConnections, ListDatabases, GetQueryDiagnostics }));
    }

    [TestCase(null, null, true, Description = "Sem catálogo declarado: v1, como River 1.3 e Ocean 1.x.")]
    [TestCase("kapibara-tools-v1", "local-agent-qwen3-v2", true)]
    [TestCase("kapibara-tools-v2", "local-agent-qwen3-v2", true)]
    [TestCase("kapibara-tools-v2", "local-agent-qwen3-v1", false, Description = "O catálogo v2 só responde com mensagens v2.")]
    [TestCase("kapibara-tools-v9", "local-agent-qwen3-v2", false)]
    public void ThePackageDeclaresTheCatalog(string? toolContract, string? agentContract, bool supported)
    {
        var metadata = new LocalModelMetadata
        {
            AgentContract = agentContract,
            Agent = new("qwen3-chatml-tools-v1", "chat_template.jinja", "qwen-hermes-json", "kapibara-tools-2026-10", 12, 6144, null, toolContract),
        };
        Assert.Multiple(() =>
        {
            Assert.That(AgentToolContracts.IsSupported(metadata, AgentPromptFamilies.Qwen3), Is.EqualTo(supported));
            Assert.That(AgentToolContracts.Of(metadata), Is.EqualTo(toolContract ?? AgentToolContracts.V1));
        });
    }

    [Test]
    public void TheSchemasAreValidJson()
    {
        foreach (var tool in AgentToolCatalogV2.Tools)
            Assert.DoesNotThrow(() => JsonDocument.Parse(tool.InputSchemaJson).Dispose(), tool.Name);
    }
}
