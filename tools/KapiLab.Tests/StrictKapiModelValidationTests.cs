using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.KapiLab.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Tests;

[TestFixture]
public sealed class StrictKapiModelValidationTests
{
    private static readonly string[] BasicCapabilities = ["chat", "fim"];
    private static readonly string[] AgentCapabilities = ["chat", "agent", "tools", "reasoning"];

    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    private static string Metadata(string minimum = "0.15.2", string schema = StrictKapiModelValidation.MetadataSchema,
        string contextContract = "editor-context-v1") =>
        JsonSerializer.Serialize(new
        {
            schema,
            contextContract,
            capabilities = BasicCapabilities,
            runtime = new { minimumGenAi = minimum },
        });

    [Test]
    public async Task LocalSchemaValidityIsIndependentOfIdeSupportAndMinimumVersionIsSemantic()
    {
        using var package = new Package();
        package.Write("genai_config.json", "{\"model\":{\"type\":\"qwen2\",\"context_length\":4096,\"decoder\":{\"filename\":\"model.onnx\"}}}");
        package.Write("model.onnx", "synthetic-weight-fixture");
        package.Write("tokenizer_config.json", "{}");
        package.Write("tokenizer.json", JsonSerializer.Serialize(new
        {
            added_tokens = QwenFimPromptBuilder.SpecialTokens.Select((token, index) => new { content = token, id = 1000 + index }),
        }));
        package.Write("kapibarastudio-model.json", Metadata(minimum: "0.19.1"));

        var schema = StrictKapiModelValidation.ValidateMetadata(package.Root, package.Files);
        var ide = await new LocalModelCatalog(package.Root, fileAccess: package.Files).ValidateAsync(package.Root);

        Assert.Multiple(() =>
        {
            Assert.That(schema.Valid, Is.True, string.Join(",", schema.Issues));
            Assert.That(ide.Status.State, Is.EqualTo(LocalModelState.Unsupported));
        });
        package.Write("kapibarastudio-model.json", Metadata(minimum: "0.15.2"));
        Assert.That(StrictKapiModelValidation.ValidateMetadata(package.Root, package.Files).Valid, Is.True);
        Assert.That((await new LocalModelCatalog(package.Root, fileAccess: package.Files).ValidateAsync(package.Root)).Status.State,
            Is.EqualTo(LocalModelState.Available));
    }

    [TestCase("editor-context-v1", true)]
    [TestCase("editor-context-v2", true)]
    [TestCase("editor-context-v3", false)]
    public void ContextContractMustBeOneTheBuildSerializes(string contract, bool valid)
    {
        using var package = new Package();
        package.Write("kapibarastudio-model.json", Metadata(contextContract: contract));
        var result = StrictKapiModelValidation.ValidateMetadata(package.Root, package.Files);
        Assert.That(result.Valid, Is.EqualTo(valid), string.Join(",", result.Issues));
        if (!valid) Assert.That(result.Issues, Does.Contain("metadata.context_contract_unsupported"));
    }

    [Test]
    public void UnknownSchemaNpuBlockAndInvalidVersionFailClosed()
    {
        using var package = new Package();
        package.Write("kapibarastudio-model.json", Metadata(schema: "external-model-v2"));
        Assert.That(StrictKapiModelValidation.ValidateMetadata(package.Root, package.Files).Issues,
            Does.Contain("metadata.schema_unsupported"));

        package.Write("kapibarastudio-model.json", "{\"schema\":\"kapilab-kapi-model-v1\",\"contextContract\":\"editor-context-v1\",\"capabilities\":[],\"runtime\":{\"minimumGenAi\":\"0.15.2\"},\"npu\":{}}");
        Assert.That(StrictKapiModelValidation.ValidateMetadata(package.Root, package.Files).Issues,
            Does.Contain("metadata.npu_schema_unavailable"));

        package.Write("kapibarastudio-model.json", Metadata(minimum: "0.15"));
        Assert.That(StrictKapiModelValidation.ValidateMetadata(package.Root, package.Files).Issues,
            Does.Contain("metadata.runtime.minimum_genai_invalid"));
    }

    [Test]
    public void ReasoningBudgetAndTemplateHashAreCheckedWithoutLoadingWeights()
    {
        using var package = new Package();
        const string template = "{{ messages }}";
        package.Write("chat_template.jinja", template);
        string MetadataWithBudget(int preferred, string hash) => JsonSerializer.Serialize(new
        {
            schema = StrictKapiModelValidation.MetadataSchema,
            contextContract = "editor-context-v1",
            capabilities = AgentCapabilities,
            agentContract = "local-agent-qwen3-v1",
            runtime = new { minimumGenAi = "0.15.2" },
            agent = new
            {
                promptFormat = LocalModelPromptFormats.Qwen3ChatMlTools, chatTemplateFile = "chat_template.jinja",
                toolCallFormat = "qwen-hermes-json", toolSchemaVersion = "kapibara-tools-2026-10",
                maxToolCallsPerTurn = 12, maxToolResultBytes = 6144,
            },
            reasoning = new
            {
                supported = true, format = "qwen3-think", toggle = "hard", history = "strip-previous-turns",
                onBudgetExceeded = "force-close", startTokenId = 151667, endTokenId = 151668,
                defaultEnabled = true, budgetTokens = new { minimum = 1, maximum = 8192, @default = preferred },
                turnBudgetTokens = 8192, disabledGenerationSuffix = "<think></think>",
                forceCloseText = "</think>", templateSha256 = hash,
            },
            generation = new
            {
                agent = new
                {
                    maxAnswerTokensPerStep = 256,
                    sampling = new
                    {
                        thinking = new { temperature = 0.6, topP = 0.95, topK = 20 },
                        nonThinking = new { temperature = 0.7, topP = 0.8, topK = 20 },
                    },
                },
            },
        });

        package.Write("kapibarastudio-model.json", MetadataWithBudget(512, Hash(template)));
        Assert.That(StrictKapiModelValidation.ValidateMetadata(package.Root, package.Files).Valid, Is.True);
        var agentMetadata = System.Text.Json.Nodes.JsonNode.Parse(MetadataWithBudget(512, Hash(template)))!.AsObject();
        agentMetadata.Remove("agentContract");
        package.Write("kapibarastudio-model.json", agentMetadata.ToJsonString());
        Assert.That(StrictKapiModelValidation.ValidateMetadata(package.Root, package.Files).Issues,
            Does.Contain("metadata.agent_contract_unsupported"));
        agentMetadata["agentContract"] = "unknown-agent-contract";
        package.Write("kapibarastudio-model.json", agentMetadata.ToJsonString());
        Assert.That(StrictKapiModelValidation.ValidateMetadata(package.Root, package.Files).Issues,
            Does.Contain("metadata.agent_contract_unsupported"));
        package.Write("kapibarastudio-model.json", MetadataWithBudget(512, Hash(template)));

        // Tool catalog: a v2 agent contract (Ocean 2.0 onward) declares it, and only a catalog this version serves.
        void ToolCatalog(string agentContract, string? toolContract, string? expectedIssue)
        {
            var metadata = System.Text.Json.Nodes.JsonNode.Parse(MetadataWithBudget(512, Hash(template)))!.AsObject();
            metadata["agentContract"] = agentContract;
            if (toolContract is not null) metadata["agent"]!["toolContract"] = toolContract;
            package.Write("kapibarastudio-model.json", metadata.ToJsonString());
            var issues = StrictKapiModelValidation.ValidateMetadata(package.Root, package.Files).Issues;
            if (expectedIssue is null) Assert.That(issues.Where(issue => issue.Contains("tool_contract", StringComparison.Ordinal)), Is.Empty, toolContract);
            else Assert.That(issues, Does.Contain(expectedIssue), toolContract);
        }
        ToolCatalog("local-agent-qwen3-v1", null, null);
        ToolCatalog("local-agent-qwen3-v1", "kapibara-tools-v1", null);
        ToolCatalog("local-agent-qwen3-v1", "kapibara-tools-v2", "metadata.agent.tool_contract_unsupported");
        ToolCatalog("local-agent-qwen3-v2", null, "metadata.agent.tool_contract_missing");
        ToolCatalog("local-agent-qwen3-v2", "kapibara-tools-v2", null);
        ToolCatalog("local-agent-qwen3-v2", "kapibara-tools-v9", "metadata.agent.tool_contract_unsupported");
        package.Write("kapibarastudio-model.json", MetadataWithBudget(512, Hash(template)));

        package.Write("chat_template.jinja", "changed");
        Assert.That(StrictKapiModelValidation.ValidateMetadata(package.Root, package.Files).Issues,
            Does.Contain("metadata.reasoning.template_hash_mismatch"));
        package.Write("kapibarastudio-model.json", MetadataWithBudget(8193, Hash("changed")));
        Assert.That(StrictKapiModelValidation.ValidateMetadata(package.Root, package.Files).Issues,
            Does.Contain("metadata.default_invalid"));
    }

    private static string AgentPackage(string[] capabilities, bool supported, string toggle = "hard", bool defaultEnabled = false,
        string suffix = "<think>\n\n</think>\n\n", string hash = "") => JsonSerializer.Serialize(new
    {
        schema = StrictKapiModelValidation.MetadataSchema,
        contextContract = "editor-context-v1",
        capabilities,
        agentContract = "local-agent-qwen3-v1",
        runtime = new { minimumGenAi = "0.15.2" },
        agent = new
        {
            promptFormat = LocalModelPromptFormats.Qwen3ChatMlTools, chatTemplateFile = "chat_template.jinja",
            toolCallFormat = "qwen-hermes-json", toolSchemaVersion = "kapibara-tools-2026-10",
            maxToolCallsPerTurn = 2, maxToolResultBytes = 768,
        },
        reasoning = new
        {
            supported, format = "qwen3-think", toggle, history = "strip-previous-turns",
            onBudgetExceeded = "force-close", startTokenId = 151667, endTokenId = 151668,
            defaultEnabled, budgetTokens = new { minimum = 1, maximum = 64, @default = 64 },
            turnBudgetTokens = 64, disabledGenerationSuffix = suffix,
            forceCloseText = "</think>", templateSha256 = hash,
        },
        generation = new
        {
            agent = new
            {
                maxAnswerTokensPerStep = 192,
                sampling = new
                {
                    thinking = new { temperature = 0.6, topP = 0.95, topK = 20 },
                    nonThinking = new { temperature = 0.7, topP = 0.8, topK = 20 },
                },
            },
        },
    });

    [Test]
    public void APackageThatNeverReasonsDeclaresTheProtocolWithoutTheReasoningCapability()
    {
        // Nano: reasoning.supported=false sem a capability "reasoning", como o leitor do runtime aceita; o sufixo de
        // pensamento vazio continua obrigatório porque o runtime o aplica em todo passo.
        using var package = new Package();
        const string template = "{{ messages }}";
        package.Write("chat_template.jinja", template);
        string[] noReasoning = ["chat", "agent", "tools"];
        string[] withReasoning = ["chat", "agent", "tools", "reasoning"];
        IReadOnlyList<string> Issues(string json)
        {
            package.Write("kapibarastudio-model.json", json);
            return StrictKapiModelValidation.ValidateMetadata(package.Root, package.Files).Issues;
        }

        Assert.Multiple(() =>
        {
            Assert.That(Issues(AgentPackage(noReasoning, supported: false, hash: Hash(template))), Is.Empty);
            Assert.That(Issues(AgentPackage(withReasoning, supported: false, hash: Hash(template))),
                Does.Contain("metadata.reasoning.capabilities_or_support_invalid"), "A capability não acompanha supported=false.");
            Assert.That(Issues(AgentPackage(noReasoning, supported: true, hash: Hash(template))),
                Does.Contain("metadata.reasoning.capabilities_or_support_invalid"), "supported=true continua exigindo a capability.");
            Assert.That(Issues(AgentPackage(withReasoning, supported: true, hash: Hash(template))), Is.Empty);
            Assert.That(Issues(AgentPackage(noReasoning, supported: false, defaultEnabled: true, hash: Hash(template))),
                Does.Contain("metadata.reasoning.unsupported_toggle_invalid"));
            Assert.That(Issues(AgentPackage(noReasoning, supported: false, toggle: "none", defaultEnabled: true, hash: Hash(template))),
                Does.Contain("metadata.reasoning.unsupported_toggle_invalid"));
            Assert.That(Issues(AgentPackage(noReasoning, supported: false, suffix: "\n\n", hash: Hash(template))),
                Does.Contain("metadata.reasoning.disabled_suffix_invalid"));
            Assert.That(Issues(AgentPackage(noReasoning, supported: false, hash: Hash("changed"))),
                Does.Contain("metadata.reasoning.template_hash_mismatch"));
        });
    }

    [Test]
    public void ExplicitManifestHashesOnlyListedContainedFilesAndRejectsMismatch()
    {
        using var package = new Package();
        package.Write("genai_config.json", "config");
        package.Write("nested/model.onnx", "weights");
        package.Write("unlisted.txt", "not claimed by the manifest");
        string Manifest(string hash) => JsonSerializer.Serialize(new
        {
            schema = StrictKapiModelValidation.ManifestSchema,
            files = new[]
            {
                new { path = "genai_config.json", sha256 = Hash("config") },
                new { path = "nested/model.onnx", sha256 = hash },
            },
        });
        package.Write("kapicoder_manifest.json", Manifest(Hash("weights")));
        var valid = StrictKapiModelValidation.VerifyHashes(package.Root, package.Files);
        Assert.Multiple(() =>
        {
            Assert.That(valid.Valid, Is.True);
            Assert.That(valid.VerifiedFiles, Is.EqualTo(2));
        });

        package.Write("nested/model.onnx", "changed");
        Assert.That(StrictKapiModelValidation.VerifyHashes(package.Root, package.Files).Issues,
            Does.Contain("manifest.hash_mismatch"));
        package.Write("kapicoder_manifest.json", JsonSerializer.Serialize(new
        {
            schema = StrictKapiModelValidation.ManifestSchema,
            files = new[] { new { path = "../outside.txt", sha256 = Hash("outside") } },
        }));
        Assert.That(StrictKapiModelValidation.VerifyHashes(package.Root, package.Files).Issues,
            Does.Contain("manifest.entry_invalid"));
    }

    [Test]
    public void MissingOrUnversionedManifestCannotClaimIntegrity()
    {
        using var package = new Package();
        Assert.That(StrictKapiModelValidation.VerifyHashes(package.Root, package.Files).Valid, Is.False);
        package.Write("kapicoder_manifest.json", JsonSerializer.Serialize(new
        {
            schema = "unknown-manifest-v2",
            files = new[] { new { path = "model.onnx", sha256 = Hash("weights") } },
        }));
        Assert.That(StrictKapiModelValidation.VerifyHashes(package.Root, package.Files).Issues,
            Does.Contain("manifest.schema_unsupported"));
    }

    [Test]
    public void DuplicatePropertiesAndManifestPathAliasesAreRejected()
    {
        using var package = new Package();
        package.Write("kapibarastudio-model.json",
            "{\"schema\":\"kapilab-kapi-model-v1\",\"schema\":\"kapilab-kapi-model-v1\",\"contextContract\":\"editor-context-v1\",\"capabilities\":[],\"runtime\":{\"minimumGenAi\":\"0.15.2\"}}");
        Assert.That(StrictKapiModelValidation.ValidateMetadata(package.Root, package.Files).Issues,
            Does.Contain("metadata.object_or_duplicate_property"));

        package.Write("asset.bin", "asset");
        var entries = new[]
        {
            new { path = "asset.bin", sha256 = Hash("asset") },
            new { path = "asset.bin", sha256 = Hash("asset") },
        };
        package.Write("kapicoder_manifest.json", JsonSerializer.Serialize(new
        {
            schema = StrictKapiModelValidation.ManifestSchema, files = entries,
        }));
        Assert.That(StrictKapiModelValidation.VerifyHashes(package.Root, package.Files).Issues,
            Does.Contain("manifest.path_duplicate"));

        package.Write("kapicoder_manifest.json", JsonSerializer.Serialize(new
        {
            schema = StrictKapiModelValidation.ManifestSchema,
            files = new[] { new { path = "kapicoder_manifest.json", sha256 = Hash("placeholder") } },
        }));
        Assert.That(StrictKapiModelValidation.VerifyHashes(package.Root, package.Files).Issues,
            Does.Contain("manifest.entry_invalid"));
    }
}
