using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

/// <summary>KS-US11: pacotes de agente de outras famílias (DeepSeek-R1 sobre Qwen3, Qwen3.5) com pacotes sintéticos em disco.</summary>
[TestFixture]
public sealed class AgentPromptFamilyCatalogTests
{
    private static readonly (string Content, int Id)[] R1Tokens =
        [("<｜begin▁of▁sentence｜>", 151643), ("<｜end▁of▁sentence｜>", 151645), ("<tool_call>", 151657), ("</tool_call>", 151658),
         ("<think>", 151667), ("</think>", 151668), ("<｜User｜>", 151669), ("<｜Assistant｜>", 151670)];

    private static readonly (string Content, int Id)[] Qwen35Tokens =
        [("<|endoftext|>", 248044), ("<|im_start|>", 248045), ("<|im_end|>", 248046), ("<tool_call>", 248058),
         ("</tool_call>", 248059), ("<think>", 248068), ("</think>", 248069)];

    private static string CreateAgentPackage(string directory, string folder, string modelType, string promptFormat,
        string? agentContract, (string Content, int Id)[] tokens)
    {
        var root = Path.Combine(directory, folder);
        Directory.CreateDirectory(root);
        File.WriteAllText(Path.Combine(root, "genai_config.json"),
            $"{{\"model\":{{\"type\":\"{modelType}\",\"context_length\":4096,\"decoder\":{{\"filename\":\"model.onnx\"}}}}}}");
        File.WriteAllText(Path.Combine(root, "model.onnx"), "synthetic");
        File.WriteAllText(Path.Combine(root, "tokenizer_config.json"), "{}");
        File.WriteAllText(Path.Combine(root, "tokenizer.json"),
            JsonSerializer.Serialize(new { added_tokens = tokens.Select(token => new { content = token.Content, id = token.Id }) }));
        File.WriteAllText(Path.Combine(root, "chat_template.jinja"), "{{ messages }}{{ tools }}");
        var metadata = new Dictionary<string, object?>
        {
            ["name"] = folder,
            ["capabilities"] = new[] { "chat", "agent", "tools" },
            ["agent"] = new
            {
                promptFormat, chatTemplateFile = "chat_template.jinja", toolCallFormat = "qwen-hermes-json",
                toolSchemaVersion = "kapibara-tools-2026-10", maxToolCallsPerTurn = 12, maxToolResultBytes = 6144
            },
            ["generation"] = new
            {
                agent = new
                {
                    maxAnswerTokensPerStep = 64,
                    sampling = new
                    {
                        thinking = new { temperature = 0.6, topP = 0.95, topK = 20 },
                        nonThinking = new { temperature = 0.7, topP = 0.8, topK = 20 }
                    }
                }
            }
        };
        if (agentContract is not null) metadata["agentContract"] = agentContract;
        File.WriteAllText(Path.Combine(root, LocalModelMetadata.FileName), JsonSerializer.Serialize(metadata));
        return root;
    }

    private static Task<LocalModelValidation> Validate(string directory, string path) =>
        new LocalModelCatalog(directory, fileAccess: new LocalModelFileAccess()).ValidateAsync(path);

    [Test]
    public async Task DeepSeekR1Qwen3PackageIsServedAsAnAgentOfItsOwnFamily()
    {
        using var models = new SyntheticDirectory();
        var path = CreateAgentPackage(models.Path, "R1-Agent", "qwen3", LocalModelPromptFormats.DeepSeekR1Qwen3Tools,
            "local-agent-r1q3-v1", R1Tokens);

        var validation = await Validate(models.Path, path);
        var capabilities = LocalAgentProvider.CapabilitiesOf(validation.Model!, out var contractSupported);

        Assert.Multiple(() =>
        {
            Assert.That(validation.Validity, Is.EqualTo(LocalModelValidity.Valid), validation.Status.Message);
            Assert.That(validation.Model!.PromptFormat, Is.EqualTo(LocalModelPromptFormats.DeepSeekR1Qwen3Tools));
            Assert.That(validation.Model.Architecture, Is.EqualTo("Qwen3"));
            Assert.That(contractSupported, Is.True);
            Assert.That(capabilities.ToolCalling, Is.True);
        });
    }

    [Test]
    public async Task AContractOfAnotherFamilyIsNotServedAsAnAgent()
    {
        using var models = new SyntheticDirectory();
        var path = CreateAgentPackage(models.Path, "R1-Wrong-Contract", "qwen3", LocalModelPromptFormats.DeepSeekR1Qwen3Tools,
            "local-agent-qwen3-v1", R1Tokens);

        var validation = await Validate(models.Path, path);
        var capabilities = LocalAgentProvider.CapabilitiesOf(validation.Model!, out var contractSupported);

        Assert.Multiple(() =>
        {
            Assert.That(validation.Validity, Is.EqualTo(LocalModelValidity.Valid), validation.Status.Message);
            Assert.That(contractSupported, Is.False);
            Assert.That(capabilities.ToolCalling, Is.False);
        });
    }

    [Test]
    public async Task DeepSeekR1PackageWithoutItsRoleMarkersIsUnsupported()
    {
        using var models = new SyntheticDirectory();
        var path = CreateAgentPackage(models.Path, "R1-No-Roles", "qwen3", LocalModelPromptFormats.DeepSeekR1Qwen3Tools,
            "local-agent-r1q3-v1", R1Tokens.Where(token => token.Content != "<｜User｜>").ToArray());

        var validation = await Validate(models.Path, path);

        Assert.That(validation.Validity, Is.EqualTo(LocalModelValidity.Unsupported), validation.Status.Message);
    }

    [Test]
    public async Task Qwen35PackageIsServedAsAnAgentOfItsOwnFamily()
    {
        using var models = new SyntheticDirectory();
        var path = CreateAgentPackage(models.Path, "Qwen35-Agent", "qwen3_5", LocalModelPromptFormats.Qwen35ChatMlTools,
            "local-agent-qwen35-v1", Qwen35Tokens);

        var validation = await Validate(models.Path, path);
        var capabilities = LocalAgentProvider.CapabilitiesOf(validation.Model!, out var contractSupported);

        Assert.Multiple(() =>
        {
            Assert.That(validation.Validity, Is.EqualTo(LocalModelValidity.Valid), validation.Status.Message);
            Assert.That(validation.Model!.PromptFormat, Is.EqualTo(LocalModelPromptFormats.Qwen35ChatMlTools));
            Assert.That(validation.Model.Architecture, Is.EqualTo("Qwen3.5"));
            Assert.That(contractSupported, Is.True);
            Assert.That(capabilities.ToolCalling, Is.True);
        });
    }

    [TestCase("qwen3", "unknown-tools-v1")]
    [TestCase("qwen3_5", "qwen3-chatml-tools-v1")]
    [TestCase("qwen3", "qwen35-chatml-tools-v1")]
    public async Task APromptFormatOfAnotherModelTypeIsRejected(string modelType, string promptFormat)
    {
        using var models = new SyntheticDirectory();
        var path = CreateAgentPackage(models.Path, "Mismatch", modelType, promptFormat, null, Qwen35Tokens);

        var validation = await Validate(models.Path, path);

        Assert.That(validation.Validity, Is.Not.EqualTo(LocalModelValidity.Valid), validation.Status.Message);
    }

    [Test]
    public void FamiliesHaveDistinctFormatsAndContracts()
    {
        var families = AgentPromptFamilies.All;
        Assert.Multiple(() =>
        {
            Assert.That(families.Select(family => family.PromptFormat), Is.Unique);
            Assert.That(families.Select(family => family.ContractId), Is.Unique);
            Assert.That(AgentPromptFamilies.ForContract("local-agent-qwen3-v1"), Is.SameAs(AgentPromptFamilies.Qwen3));
            Assert.That(AgentPromptFamilies.Qwen3.ContractId, Is.EqualTo(LocalAgentPromptBuilder.ContractId));
            Assert.That(AgentPromptFamilies.IsAgentModelType("qwen2"), Is.False);
        });
    }
}
