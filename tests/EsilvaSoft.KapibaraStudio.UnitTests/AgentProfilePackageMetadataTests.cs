using System.Text;
using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

/// <summary>
/// Plano Agent DirectML: os pacotes declaram os limites do perfil no bloco <c>profile</c> (schema
/// <c>kapi-agent-profile-v1</c>) do kapibarastudio-model.json, e esses valores vencem a tabela embutida.
/// </summary>
[TestFixture]
public sealed class AgentProfilePackageMetadataTests
{
    private const long MiB = 1024L * 1024;
    private const string Root = "pkg";
    private static readonly int[] NanoWindows = [512, 1024, 2048, 4096];

    private sealed class OneFile(string json) : ILocalModelFileAccess
    {
        private readonly byte[] _bytes = Encoding.UTF8.GetBytes(json);
        public bool DirectoryExists(string path) => true;
        public IReadOnlyList<string> EnumerateDirectories(string path) => [];
        public string NormalizeDirectoryPath(string path) => path;
        public string GetDirectoryName(string path) => Path.GetDirectoryName(path) ?? "";
        public bool FileExists(string path) => Path.GetFileName(path) == LocalModelMetadata.FileName;
        public long GetFileLength(string path) => _bytes.Length;
        public IReadOnlyList<(string Path, long Length)> EnumerateTopLevelFiles(string path) => [];
        public Stream OpenRead(string path) => new MemoryStream(_bytes, writable: false);
    }

    private const string Agent = """
        "agent":{"promptFormat":"qwen3-chatml-tools-v1","chatTemplateFile":"chat_template.jinja","toolCallFormat":"qwen-hermes-json","toolSchemaVersion":"kapibara-tools-2026-10","maxToolCallsPerTurn":2,"maxToolResultBytes":768},
        "generation":{"agent":{"maxAnswerTokensPerStep":192,"sampling":{"thinking":{"temperature":0.6,"topP":0.95,"topK":20},"nonThinking":{"temperature":0.7,"topP":0.8,"topK":20}}}}
        """;

    // Nano: reasoning.supported=false, toggle hard, sem a capability "reasoning".
    private const string NanoReasoning = """
        "reasoning":{"supported":false,"format":"qwen3-think","toggle":"hard","defaultEnabled":false,"startTokenId":151667,"endTokenId":151668,
          "disabledGenerationSuffix":"<think>\n\n</think>\n\n","templateSha256":"51fa65c79bb57f058dc7ef8734884bd325fe9d45bb03a61bfef59785d3bc2da9"}
        """;

    private static string Package(string profile, string context = "\"recommendedContextTokens\":1024,\"maximumContextTokens\":2048") =>
        "{\"name\":\"Nano\",\"capabilities\":[\"chat\",\"agent\",\"tools\"]," + context + "," + Agent + "," + NanoReasoning
        + (profile.Length > 0 ? ",\"profile\":" + profile : "") + "}";

    private const string NanoProfile = """
        {"schema":"kapi-agent-profile-v1","id":"nano","variant":"dml-int4","executionProvider":"dml","targetHardware":"NVIDIA MX230 2 GB",
         "minimumDedicatedVramMiB":2048,"reserveMarginMiB":400,"maxLength":1024,"experimentalMaxLength":2048,"maxNewTokensPerGeneration":192,
         "maxToolCallsPerTurn":2,"maxToolResultBytes":768,"concurrentGenerations":1,"memoryTargetsMiB":{"vramDedicatedPeak":1400,"ramPrivatePeak":1200},
         "measuredMemoryMiB":null,"homologatedContextTokens":null,"homologatedHardware":[],"measuredOn":[]}
        """;

    private static LocalModelMetadata? Read(string json) => LocalModelMetadataReader.Read(Root, new OneFile(json));

    [Test]
    public void TheNanoProfileBlockIsReadWithItsLimitsAndWithoutReasoning()
    {
        var metadata = Read(Package(NanoProfile))!;
        var profile = metadata.AgentProfile!;
        Assert.Multiple(() =>
        {
            Assert.That(metadata.Reasoning?.Supported, Is.False);
            Assert.That(metadata.Capabilities!.Value.HasFlag(LocalModelCapabilities.Reasoning), Is.False);
            Assert.That((metadata.RecommendedContextTokens, metadata.MaximumContextTokens), Is.EqualTo(((int?)1024, (int?)2048)));
            Assert.That((profile.Id, profile.Variant, profile.MaxLength, profile.ExperimentalMaxLength), Is.EqualTo(("nano", "dml-int4", 1024, (int?)2048)));
            Assert.That((profile.ReserveMarginMiB, profile.MaxNewTokensPerGeneration, profile.MaxToolCallsPerTurn, profile.MaxToolResultBytes),
                Is.EqualTo(((int?)400, (int?)192, (int?)2, (int?)768)));
            Assert.That((profile.VramPeakMiB, profile.RamPeakMiB, profile.MeasuredVramPeakMiB), Is.EqualTo(((int?)1400, (int?)1200, (int?)null)),
                "Sem medição, vale o alvo planejado.");
            Assert.That(profile.HomologatedContextTokens, Is.Null);
        });
    }

    [Test]
    public void ARecommendedWindowEqualToTheMaximumIsAcceptedAndBecomesTheProfileWindow()
    {
        // Nano v2: recomendado 2048 = máximo 2048, então o seletor escolhe 2048 sem passar do máximo; a queda ainda divide a janela.
        var v2 = NanoProfile.Replace("\"maxLength\":1024", "\"maxLength\":2048", StringComparison.Ordinal)
            .Replace("\"maxToolCallsPerTurn\":2", "\"maxToolCallsPerTurn\":3", StringComparison.Ordinal);
        var metadata = Read(Package(v2, "\"recommendedContextTokens\":2048,\"maximumContextTokens\":2048"))!;
        var profile = AgentModelProfiles.ForInstalledPackage("KapiCoder-Mongo-Agent-Nano-agent-nano-v2-ONNX-dml-int4-b32", metadata)!;
        var budget = GpuBudgetResult.Of(new("GPU", 8L * 1024 * MiB, 0, 16L * 1024 * MiB));
        var selection = AgentProfileSelector.Select([profile], budget, null);

        Assert.Multiple(() =>
        {
            Assert.That((metadata.RecommendedContextTokens, metadata.MaximumContextTokens), Is.EqualTo(((int?)2048, (int?)2048)));
            Assert.That((profile.MaxLength, profile.ExperimentalMaxLength, profile.MaxToolCallsPerTurn), Is.EqualTo((2048, 2048, 3)));
            Assert.That(selection.ContextTokens, Is.EqualTo(2048));
            Assert.That(AgentProfileSelector.NextAfterFailure(selection, [profile], budget, null).ContextTokens, Is.EqualTo(1024));
        });
    }

    [Test]
    public void APackageThatNeverReasonsStillNeedsAClosedEmptyThinkSuffix()
    {
        // O runtime aplica o sufixo em todo passo de um pacote supported=false; sem os marcadores ele não fecharia o bloco.
        Assert.Multiple(() =>
        {
            Assert.That(Read(Package(NanoProfile))!.Reasoning!.DisabledGenerationSuffix, Is.EqualTo("<think>\n\n</think>\n\n"));
            Assert.Throws<InvalidDataException>(() => Read(Package(NanoProfile).Replace("<think>\\n\\n</think>\\n\\n", "\\n\\n", StringComparison.Ordinal)));
            Assert.Throws<InvalidDataException>(() => Read(Package(NanoProfile).Replace("\"capabilities\":[\"chat\",\"agent\",\"tools\"]",
                "\"capabilities\":[\"chat\",\"agent\",\"tools\",\"reasoning\"]", StringComparison.Ordinal)),
                "A capability reasoning exige supported=true.");
        });
    }

    [Test]
    public void AMeasuredPeakWinsOverThePlannedTarget()
    {
        var measured = NanoProfile.Replace("\"measuredMemoryMiB\":null", "\"measuredMemoryMiB\":{\"vramDedicatedPeak\":1250,\"ramPrivatePeak\":900}", StringComparison.Ordinal);
        var profile = Read(Package(measured))!.AgentProfile!;
        Assert.That((profile.VramPeakMiB, profile.RamPeakMiB), Is.EqualTo(((int?)1250, (int?)900)));
    }

    [Test]
    public void TheRepackagedMeasurementAddsSharedToDedicatedMemoryAndItsWindowsReplaceTheBuiltInTable()
    {
        // Formato dos pacotes reempacotados: pico na janela contextTokens, compartilhada à parte e picos por janela em byContext.
        var measured = NanoProfile.Replace("\"measuredMemoryMiB\":null", """
            "measuredMemoryMiB":{"contextTokens":4096,"vramDedicatedPeak":7848,"vramSharedPeak":59,"ramPrivatePeak":9200,
              "byContext":{"4096":{"vramDedicatedPeak":7848,"vramSharedPeak":59},"512":{"vramDedicatedPeak":993,"vramSharedPeak":310},
                "2048":{"vramDedicatedPeak":3518,"vramSharedPeak":52},"1024":{"vramDedicatedPeak":1498,"vramSharedPeak":389}}}
            """, StringComparison.Ordinal);
        var metadata = Read(Package(measured))!;
        var block = metadata.AgentProfile!;
        var profile = AgentModelProfiles.ForInstalledPackage("KapiCoder-Mongo-Agent-Nano-agent-nano-v2-ONNX-dml-int4-kq", metadata)!;
        Assert.Multiple(() =>
        {
            Assert.That((block.MeasuredVramPeakMiB, block.MeasuredVramSharedPeakMiB, block.MeasuredContextTokens), Is.EqualTo(((int?)7848, (int?)59, (int?)4096)));
            Assert.That(block.VramPeakMiB, Is.EqualTo(7848 + 59), "O seletor soma dedicada e compartilhada.");
            Assert.That(block.MeasuredVramPeaksByContext.Select(peak => (peak.ContextTokens, peak.VramBytes / MiB)),
                Is.EqualTo(new[] { (512, 993L + 310), (1024, 1498L + 389), (2048, 3518L + 52), (4096, 7848L + 59) }), "Em ordem de janela.");
            Assert.That(profile.EstimatedVramBytes(1024), Is.EqualTo((1498 + 389) * MiB), "byContext substitui a tabela embutida, sem reescalar.");
            Assert.That(profile.EstimatedVramBytes(512), Is.EqualTo((993 + 310) * MiB));
            Assert.Throws<InvalidDataException>(() => Read(Package(measured.Replace("\"512\":", "\"meio\":", StringComparison.Ordinal))),
                "Chave de byContext que não é janela invalida o pacote.");
            Assert.Throws<InvalidDataException>(() => Read(Package(measured.Replace("\"512\":{\"vramDedicatedPeak\":993,", "\"512\":{", StringComparison.Ordinal))),
                "Janela sem pico dedicado invalida o pacote.");
        });
    }

    [Test]
    public void APackageWithoutMeasurementKeepsTheBuiltInMeasuredPeaksEvenWithAPlannedTarget()
    {
        // Nano v0.2.0-preview foi publicado com measuredMemoryMiB null; os picos embutidos (mesma arquitetura e receita) continuam.
        var nano = AgentModelProfiles.Nano;
        var withoutMeasurement = Read(Package(NanoProfile.Replace("\"maxLength\":1024", "\"maxLength\":4096", StringComparison.Ordinal)
            .Replace("\"experimentalMaxLength\":2048", "\"experimentalMaxLength\":4096", StringComparison.Ordinal),
            "\"recommendedContextTokens\":4096,\"maximumContextTokens\":4096"))!;
        var profile = AgentModelProfiles.ForInstalledPackage(nano.InstallFolderName, withoutMeasurement)!;
        Assert.Multiple(() =>
        {
            Assert.That(withoutMeasurement.AgentProfile!.MeasuredVramPeakMiB, Is.Null);
            Assert.That(withoutMeasurement.AgentProfile.TargetVramPeakMiB, Is.EqualTo(1400), "O bloco traz um alvo planejado.");
            Assert.That(NanoWindows.Select(profile.EstimatedVramBytes), Is.EqualTo(NanoWindows.Select(nano.EstimatedVramBytes)),
                "O alvo planejado não reescala picos medidos.");
        });
    }

    [Test]
    public void ASinglePeakMeasuredAtAnotherWindowScalesTheBuiltInTableAtThatWindow()
    {
        var lite = AgentModelProfiles.Lite;
        var package = lite.WithPackage(new()
        {
            Id = "lite", MaxLength = 4096, MeasuredContextTokens = 2048, MeasuredVramPeakMiB = 2000, MeasuredVramSharedPeakMiB = 514,
        }, "lite-export");
        Assert.Multiple(() =>
        {
            Assert.That(package.EstimatedVramBytes(2048), Is.EqualTo(2514 * MiB), "O pico declarado vale na janela em que foi medido.");
            Assert.That(package.EstimatedVramBytes(4096), Is.EqualTo((long)Math.Ceiling(lite.EstimatedVramBytes(4096) * (2514.0 / 5028))),
                "As outras janelas seguem a mesma proporção.");
        });
    }

    [Test]
    public void AnotherSchemaIsIgnoredAndAMalformedLimitInvalidatesThePackage()
    {
        Assert.Multiple(() =>
        {
            Assert.That(Read(Package(NanoProfile.Replace("kapi-agent-profile-v1", "kapi-agent-profile-v9", StringComparison.Ordinal)))!.AgentProfile, Is.Null,
                "Um pacote mais novo continua carregando como agente comum.");
            Assert.That(Read(Package(""))!.AgentProfile, Is.Null);
            Assert.Throws<InvalidDataException>(() => Read(Package(NanoProfile.Replace("\"maxLength\":1024", "\"maxLength\":\"1024\"", StringComparison.Ordinal))));
            Assert.Throws<InvalidDataException>(() => Read(Package(NanoProfile.Replace("\"experimentalMaxLength\":2048", "\"experimentalMaxLength\":512", StringComparison.Ordinal))),
                "O máximo experimental não fica abaixo do recomendado.");
            Assert.Throws<InvalidDataException>(() => Read(Package(NanoProfile, "\"recommendedContextTokens\":4096,\"maximumContextTokens\":2048")));
        });
    }

    [Test]
    public void DeclaredLimitsWinOverTheBuiltInTableAndTheFolderIsKept()
    {
        var package = new LocalModelAgentProfileMetadata
        {
            Id = "lite", Variant = "dml-int4-b32", MaxLength = 4096, ExperimentalMaxLength = 8192, ReserveMarginMiB = 1024,
            MaxNewTokensPerGeneration = 512, MaxToolCallsPerTurn = 4, MaxToolResultBytes = 4096, MeasuredVramPeakMiB = 4608, TargetRamPeakMiB = 2560,
        };
        var metadata = new LocalModelMetadata { AgentProfile = package };

        var local = AgentModelProfiles.ForInstalledPackage("KapiCoder-Mongo-Agent-Lite-base-smoke-ONNX-dml-int4-b32", metadata)!;
        var download = AgentModelProfiles.ForInstalledPackage(AgentModelProfiles.Lite.InstallFolderName, null)!;

        Assert.Multiple(() =>
        {
            Assert.That(local.Id, Is.EqualTo("lite"));
            Assert.That(local.FolderName, Is.EqualTo("KapiCoder-Mongo-Agent-Lite-base-smoke-ONNX-dml-int4-b32"));
            Assert.That(local.MarginBytes, Is.EqualTo(1024 * MiB));
            Assert.That(local.MinimumVramBytes, Is.EqualTo(4608 * MiB), "O pico medido declarado vale na janela recomendada.");
            Assert.That(local.MinimumRamBytes, Is.EqualTo(2560 * MiB));
            Assert.That(local.MaxToolResultBytes, Is.EqualTo(4096));
            Assert.That(download, Is.EqualTo(AgentModelProfiles.Lite), "Sem bloco profile, a pasta de download usa a tabela embutida.");
            Assert.That(download.FolderName, Is.EqualTo(AgentModelProfiles.Lite.InstallFolderName));
        });
    }

    [Test]
    public void TheStandardIdIsResolvedByVariantAndUnknownIdsAreNotApplied()
    {
        static LocalModelAgentProfileMetadata Block(string id, string? variant) => new() { Id = id, Variant = variant, MaxLength = 4096 };
        Assert.Multiple(() =>
        {
            Assert.That(AgentModelProfiles.FindForPackage(Block("standard", "dml-int4-b32")), Is.SameAs(AgentModelProfiles.StandardInt4));
            Assert.That(AgentModelProfiles.FindForPackage(Block("standard", "dml-fp16")), Is.SameAs(AgentModelProfiles.StandardFp16));
            Assert.That(AgentModelProfiles.FindForPackage(Block("nano", null)), Is.SameAs(AgentModelProfiles.Nano));
            Assert.That(AgentModelProfiles.FindForPackage(Block("mega", null)), Is.Null);
            var unknown = new LocalModelMetadata { AgentProfile = Block("mega", null) };
            Assert.That(AgentModelProfiles.ForInstalledPackage(AgentModelProfiles.Nano.InstallFolderName, unknown), Is.EqualTo(AgentModelProfiles.Nano),
                "Um bloco de perfil desconhecido não altera o perfil indicado pela pasta.");
            Assert.That(AgentModelProfiles.ForInstalledPackage("outro-pacote", unknown), Is.Null);
        });
    }

    [Test]
    public void TheSelectorPicksTheInstalledPackageOfAProfileByIdWithItsOwnLimits()
    {
        var local = AgentModelProfiles.Lite.WithPackage(new() { Id = "lite", MaxLength = 4096, ReserveMarginMiB = 1024, MeasuredVramPeakMiB = 4608 }, "lite-export");
        var budget = GpuBudgetResult.Of(new("GPU", 5500 * MiB, 0, 6144 * MiB));

        var automatic = AgentProfileSelector.Select([local], budget, null);
        var manual = AgentProfileSelector.Select([local], budget, null, "lite");

        Assert.Multiple(() =>
        {
            Assert.That(automatic.Profile, Is.SameAs(local));
            Assert.That(automatic.ContextTokens, Is.EqualTo(2048), "4608 MiB + 1 GiB de margem não cabem em 5500 MiB a 4096 tokens.");
            Assert.That(manual.Profile, Is.SameAs(local));
        });
    }
}
