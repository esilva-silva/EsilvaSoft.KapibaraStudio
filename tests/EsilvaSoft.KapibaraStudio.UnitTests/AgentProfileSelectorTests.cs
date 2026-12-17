using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

/// <summary>
/// Plano Agent DirectML, Parte B (B1/B3): catálogo de perfis do agente local e escolha pelo orçamento de VRAM/RAM, com
/// a cadeia de queda (contexto menor → perfil inferior → agente indisponível). Sem GPU: o orçamento é um valor dado.
/// </summary>
[TestFixture]
public sealed class AgentProfileSelectorTests
{
    private const long GiB = 1024L * 1024 * 1024;
    [Test]
    public void DewUsesSharedMemoryThenCpuAndNeverOverridesPinnedHardware()
    {
        var mx = new GpuMemoryBudget("MX550", 2 * GiB, 0, 2 * GiB) { DeviceKey = "mx" };
        var iris = new GpuMemoryBudget("Iris Xe", 8 * GiB, 0, GiB / 8) { DeviceKey = "iris", IsIntegrated = true };
        var profile = AgentModelProfiles.Nano;
        var first = AgentProfileSelector.SelectDew(profile, [iris, mx], 35 * GiB, "");
        var second = AgentProfileSelector.SelectDew(profile, [iris, mx], 35 * GiB, "", first, true);
        var third = AgentProfileSelector.SelectDew(profile, [iris, mx], 35 * GiB, "", second, true);
        Assert.Multiple(() =>
        {
            Assert.That((first.DewRoute?.Key, first.ContextTokens), Is.EqualTo(("mx", 512)));
            Assert.That((second.DewRoute?.Key, second.ContextTokens), Is.EqualTo(("iris", 2048)));
            Assert.That((third.DewRoute?.Key, third.ContextTokens), Is.EqualTo(("cpu", 4096)));
            Assert.That(AgentProfileSelector.SelectDew(profile, [mx, iris], 35 * GiB, "mx", first, true).IsAvailable, Is.False);
            Assert.That(AgentProfileSelector.SelectDew(profile, [iris], 35 * GiB, "mx").IsAvailable, Is.False);
            Assert.That(AgentProfileSelector.SelectDew(profile, [mx, iris], 35 * GiB, "cpu").DewRoute?.IsCpu, Is.True);
            Assert.That(AgentProfileSelector.SelectDew(profile, [], 35 * GiB, "").DewRoute?.IsCpu, Is.True);
            Assert.That(AgentProfileSelector.SelectDew(profile, [iris], GiB, "").IsAvailable, Is.False);
            Assert.That(AgentProfileSelector.SelectDew(profile, [mx with { CurrentUsageBytes = GiB }, iris], 35 * GiB, "").DewRoute?.Key, Is.EqualTo("iris"));
            Assert.That(AgentProfileSelector.SelectDew(profile, [iris], 35 * GiB, "iris", second).ContextTokens, Is.EqualTo(1024));
        });
    }

    private static readonly AgentModelProfile[] Every = [.. AgentModelProfiles.All];
    private static readonly AgentModelProfile[] NonExperimental = [AgentModelProfiles.Nano, AgentModelProfiles.Lite, AgentModelProfiles.Ocean];
    private static readonly string[] Ids = ["nano", "lite", "lite-b", "standard-int4", "standard-fp16", "ocean-fp16"];
    private static readonly long[] Margins = [(long)(0.4 * GiB), 1 * GiB, 1 * GiB, 2 * GiB, 2 * GiB, 2 * GiB];
    private static readonly int[] Windows = [4096, 4096, 4096, 8192, 8192, 8192];
    private static readonly int[] NewTokens = [192, 512, 512, 1024, 1024, 1024];
    private static readonly int[] ToolCalls = [3, 4, 4, 12, 12, 12];
    private static readonly int[] ExperimentalWindows = [4096, 8192, 8192, 16384, 16384, 16384];
    private static readonly int[] ResultBytes = [768, 4096, 4096, 6144, 6144, 6144];
    private static readonly int[] NanoMeasuredWindows = [512, 1024, 2048, 4096];
    private static readonly long[] NanoMeasuredPeaksMiB = [993 + 310, 1498 + 389, 3518 + 52, 7848 + 59];
    private static readonly int[] LiteMeasuredWindows = [2048, 4096, 8192];
    private static readonly long[] LiteMeasuredPeaksMiB = [6271 + 1270, 12138 + 693, 15685 + 10307];
    private static readonly long[] LiteBMeasuredPeaksMiB = [6325 + 693, 12192 + 83, 15868 + 10179];

    private static GpuBudgetResult Free(double gib, double dedicated = 16) =>
        GpuBudgetResult.Of(new("GPU de teste", (long)(gib * GiB), 0, (long)(dedicated * GiB)));

    [Test]
    public void ProfilesCarryThePlannedLimitsAndInstallFolders()
    {
        Assert.Multiple(() =>
        {
            Assert.That(Every.Select(profile => profile.Id), Is.EqualTo(Ids));
            Assert.That(Every.Select(profile => profile.MarginBytes), Is.EqualTo(Margins));
            Assert.That(Every.Select(profile => profile.MaxLength), Is.EqualTo(Windows));
            Assert.That(Every.Select(profile => profile.ExperimentalMaxLength), Is.EqualTo(ExperimentalWindows),
                "Janela máxima de treino; o padrão continua sendo a recomendada.");
            Assert.That(Every.Select(profile => profile.MaxNewTokens), Is.EqualTo(NewTokens));
            Assert.That(Every.Select(profile => profile.MaxToolCallsPerTurn), Is.EqualTo(ToolCalls));
            Assert.That(Every.Select(profile => profile.MaxToolResultBytes), Is.EqualTo(ResultBytes));
            Assert.That(AgentModelProfiles.Nano.Reasoning, Is.EqualTo(AgentProfileReasoning.ShortSwitchable), "Nano v0.2.0-preview: raciocínio curto ligável.");
            Assert.That(AgentModelProfiles.Nano.ReasoningBudgetTokens, Is.EqualTo(512), "Teto do perfil; o padrão 256 e o desligado vêm do pacote.");
            Assert.That(AgentModelProfiles.Lite.Reasoning, Is.EqualTo(AgentProfileReasoning.ShortSwitchable));
            Assert.That(AgentModelProfiles.Lite.ReasoningBudgetTokens, Is.EqualTo(512), "Teto do perfil; o padrão 256 vem do pacote.");
            Assert.That(AgentModelProfiles.StandardFp16.InstallFolderName, Is.EqualTo("KapiCoder-Ocean-Classic-Mongo-ONNX-dml-fp16"),
                "A pasta instalada do Standard FP16 é a mesma do download publicado.");
            Assert.That(AgentModelProfiles.StandardInt4.InstallFolderName, Is.EqualTo("KapiCoder-Ocean-Classic-Mongo-ONNX-dml-int4"));
            Assert.That(AgentModelProfiles.Nano.InstallFolderName, Is.EqualTo("KapiCoder-Dew-Mongo-ONNX-dml-int4"));
            Assert.That(AgentModelProfiles.Lite.InstallFolderName, Is.EqualTo("KapiCoder-River-Mongo-ONNX-dml-fp16"));
            Assert.That(AgentModelProfiles.LiteB.InstallFolderName, Is.EqualTo("KapiCoder-River-B-Mongo-ONNX-dml-fp16"));
            Assert.That(AgentModelProfiles.FindByInstallFolder("KapiCoder-River-B-Mongo-ONNX-dml-fp16"), Is.SameAs(AgentModelProfiles.LiteB));
            Assert.That(AgentModelProfiles.FindByInstallFolder("kapicoder-mongo-agent-lite-onnx-dml-int4"), Is.SameAs(AgentModelProfiles.Lite),
                "O pacote INT4 do River 1.2 já instalado continua reconhecido.");
            Assert.That(AgentModelProfiles.FindByInstallFolder("KapiCoder-River-Mongo-ONNX-dml-int4"), Is.SameAs(AgentModelProfiles.Lite));
            Assert.That(AgentModelProfiles.FindByInstallFolder("KapiCoder-Mist-Mongo-ONNX-cpu-int4"), Is.Null, "Pacote de autocomplete não é perfil do agente.");
        });
    }

    [Test]
    public void TheRiverTagsArePinnedAndTheRetiredClassicAndDewAreNotPublished()
    {
        Assert.Multiple(() =>
        {
            Assert.That(AgentModelProfiles.StandardFp16.Repository, Is.EqualTo(AgentModelPublications.Repository));
            Assert.That(AgentModelProfiles.StandardFp16.Revision, Is.Null, "Ocean Classic saiu do Hub.");
            Assert.That(AgentModelProfiles.StandardFp16.IsPublished, Is.False);
            Assert.That(AgentModelProfiles.Nano.IsPublished, Is.False, "Dew saiu do Hub.");
            Assert.That((AgentModelProfiles.Lite.Tag, AgentModelProfiles.Lite.Revision),
                Is.EqualTo(("v1.3.0", "2b892548488c9b3098d53cf626c0a305655c9c85")));
            Assert.That((AgentModelProfiles.LiteB.Tag, AgentModelProfiles.LiteB.Revision),
                Is.EqualTo(("v1.3.0-b", "90f0838cdb3d9e0a754ae9ae373961473e1643bd")));
            Assert.That(AgentModelProfiles.LiteB.IsExperimental, Is.True, "River 1.3-b ficou abaixo do River 1.3: só escolha manual.");
            Assert.That(AgentModelProfiles.Published, Is.EqualTo(Every.Where(profile => AgentModelPublications.IsPinnedRevision(profile.Revision))));
            Assert.That(AgentModelPublications.IsPinnedRevision(null), Is.False);
            Assert.That(AgentModelPublications.IsPinnedRevision("REVISION_PENDING_REVISION_PENDING_REVISIO"), Is.False);
        });
    }

    [Test]
    public void TheDownloadListsOnlyPinnedPublicationsAndEveryPublishedProfileOnce()
    {
        var repositories = HuggingFaceModelSource.DefaultRepositories;
        Assert.Multiple(() =>
        {
            Assert.That(repositories.Where(repository => repository.Revision is not null)
                .All(repository => AgentModelPublications.IsPinnedRevision(repository.Revision)), Is.True,
                "Uma revisão pendente nunca chega à listagem (antes, derrubava o construtor).");
            foreach (var profile in AgentModelProfiles.All)
            {
                var listed = repositories.Count(repository => repository.Repository == profile.Repository && repository.Revision == profile.Revision
                    && (repository.VariantFolder is null || repository.VariantFolder == profile.Folder));
                Assert.That(listed, Is.EqualTo(profile.IsPublished ? 1 : 0), profile.Id);
            }
        });
    }

    [Test]
    public void AutomaticPicksTheLargestNonExperimentalProfileThatFitsWithItsMargin()
    {
        Assert.Multiple(() =>
        {
            // Standard FP16 em 8192: pico medido de 49485 MiB (dedicada + compartilhada) + 2 GiB de margem.
            var large = AgentProfileSelector.Select(Every, Free(52, dedicated: 64), 64 * GiB);
            Assert.That(large.Profile, Is.SameAs(AgentModelProfiles.Ocean));
            Assert.That(large.ContextTokens, Is.EqualTo(8192));
            Assert.That(large.FitsBudget && !large.Downgraded && !large.ReducedContext, Is.True);

            // 16 GiB livres: Standard FP16 em 4096 pede 19143 MiB + 2 GiB e não cabe; Lite FP16 em 4096 pede 12831 MiB + 1 GiB.
            var rx7800 = AgentProfileSelector.Select(Every, Free(16), 32 * GiB);
            Assert.That(rx7800.Profile, Is.SameAs(AgentModelProfiles.Lite), "Standard INT4 experimental não é escolhido automaticamente.");
            Assert.That(rx7800.ContextTokens, Is.EqualTo(4096));
            Assert.That(rx7800.Downgraded, Is.True);

            // Lite FP16 em 2048 pede 7541 MiB + 1 GiB e não cabe em 5,5 GiB; o Nano em 2048 (3570 MiB + 0,4 GiB) cabe.
            var rtx3060 = AgentProfileSelector.Select(Every, Free(5.5, dedicated: 6), 16 * GiB);
            Assert.That(rtx3060.Profile, Is.SameAs(AgentModelProfiles.Nano));
            Assert.That(rtx3060.ContextTokens, Is.EqualTo(2048));

            // Com 9 GiB livres o Lite FP16 em 2048 já cabe (4096 pede 12831 MiB + 1 GiB); o River B experimental nunca é escolhido.
            var nine = AgentProfileSelector.Select(Every, Free(9, dedicated: 10), 16 * GiB);
            Assert.That((nine.Profile?.Id, nine.ContextTokens), Is.EqualTo(((string?)"lite", 2048)));
            Assert.That(rtx3060.Downgraded, Is.True);

            // Picos medidos do Nano v2 + 0,4 GiB de margem: 512 pede 1303 MiB + margem (1,67 GiB) e 1024, 1887 MiB + margem
            // (2,24 GiB). Uma GPU de 2 GB com 1,6 GiB livres fica sem agente; com 1,75 GiB, roda em 512.
            var mx230 = AgentProfileSelector.Select(Every, Free(1.6, dedicated: 2), 6 * GiB);
            Assert.That(mx230.UnavailableReason, Is.EqualTo(AgentProfileUnavailableReason.InsufficientMemory));
            var mx230Idle = AgentProfileSelector.Select(Every, Free(1.75, dedicated: 2), 6 * GiB);
            Assert.That((mx230Idle.Profile?.Id, mx230Idle.ContextTokens), Is.EqualTo(((string?)"nano", 512)));
        });
    }

    [Test]
    public void NanoEstimatesTheMeasuredPeakOfEachWindowInsteadOfAWeightsPlusKvLine()
    {
        const long MiB = 1024L * 1024;
        var nano = AgentModelProfiles.Nano;
        Assert.Multiple(() =>
        {
            Assert.That(NanoMeasuredWindows.Select(nano.EstimatedVramBytes),
                Is.EqualTo(NanoMeasuredPeaksMiB.Select(peak => peak * MiB)), "Picos do agent-nano-v2 INT4 k_quant, dedicada + compartilhada.");
            Assert.That(nano.EstimatedVramBytes(1500), Is.EqualTo(3570 * MiB), "Janela entre medições usa o pico da medição maior.");
            Assert.That(nano.EstimatedVramBytes(8192), Is.EqualTo(4 * 7907 * MiB), "Acima da maior medição, cresce de forma quadrática.");
            Assert.That(nano.MinimumVramBytes, Is.EqualTo(7907 * MiB), "A tela de perfis mostra o pico da janela recomendada.");

            Assert.That(AgentProfileSelector.Select([nano], Free(8.5), 16 * GiB).ContextTokens, Is.EqualTo(4096),
                "7907 MiB + 0,4 GiB de margem cabem em 8,5 GiB livres.");
            Assert.That(AgentProfileSelector.Select([nano], Free(8), 16 * GiB).ContextTokens, Is.EqualTo(2048),
                "Em 8 GiB livres a janela 4096 não cabe; a queda para 2048 libera mais da metade do pico.");

            var package = nano.WithPackage(new() { Id = "nano", MaxLength = 4096, MeasuredVramPeakMiB = 3900, MeasuredVramSharedPeakMiB = 53 },
                nano.InstallFolderName);
            Assert.That(package.EstimatedVramBytes(4096), Is.EqualTo(3953 * MiB), "O pico declarado pelo pacote vale em maxLength.");
            Assert.That(package.EstimatedVramBytes(2048), Is.EqualTo((long)Math.Ceiling(3570 * MiB * (3953.0 / 7907))),
                "As outras janelas seguem a mesma proporção.");
        });
    }

    [Test]
    public void LiteAndStandardEstimateTheirMeasuredDedicatedPlusSharedPeaks()
    {
        const long MiB = 1024L * 1024;
        Assert.Multiple(() =>
        {
            Assert.That(LiteMeasuredWindows.Select(AgentModelProfiles.Lite.EstimatedVramBytes),
                Is.EqualTo(LiteMeasuredPeaksMiB.Select(peak => peak * MiB)), "River 1.3, agent-lite-v1 FP16.");
            Assert.That(LiteMeasuredWindows.Select(AgentModelProfiles.LiteB.EstimatedVramBytes),
                Is.EqualTo(LiteBMeasuredPeaksMiB.Select(peak => peak * MiB)), "River 1.3-b, kd-river-p FP16.");
            Assert.That(AgentModelProfiles.StandardInt4.EstimatedVramBytes(4096), Is.EqualTo((13588 + 983) * MiB));
            Assert.That(AgentModelProfiles.StandardFp16.EstimatedVramBytes(4096), Is.EqualTo((15882 + 3261) * MiB));
            Assert.That(AgentModelProfiles.StandardFp16.EstimatedVramBytes(8192), Is.EqualTo((16006 + 33479) * MiB),
                "Em 8192 a dedicada para no teto da placa e o excedente transborda para a compartilhada: não cabe em 16 GB.");
            Assert.That(AgentModelProfiles.StandardInt4.EstimatedVramBytes(2048), Is.EqualTo((13588 + 983) * MiB),
                "Abaixo da menor medição vale o menor pico medido.");
        });
    }

    [Test]
    public void AProfileReducesItsContextBeforeALowerProfileIsConsidered()
    {
        // Standard FP16: 49485 MiB + 2 GiB de margem em 8192 não cabem em 24 GiB; 19143 MiB + 2 GiB em 4096, sim.
        var selection = AgentProfileSelector.Select(NonExperimental, Free(24, dedicated: 24), 32 * GiB);
        Assert.Multiple(() =>
        {
            Assert.That(selection.Profile, Is.SameAs(AgentModelProfiles.Ocean));
            Assert.That(selection.ContextTokens, Is.EqualTo(4096));
            Assert.That(selection.ReducedContext, Is.True);
            Assert.That(selection.Downgraded, Is.False);
        });
    }

    [Test]
    public void AvailableMemoryAlsoBoundsTheProfile()
    {
        var selection = AgentProfileSelector.Select(NonExperimental, Free(16), (long)(2 * GiB));
        Assert.That(selection.Profile, Is.SameAs(AgentModelProfiles.Nano), "Lite exige 2,5 GiB de RAM e Standard 4 GiB.");
    }

    [Test]
    public void NothingFittingNoDirectMlAndNothingInstalledAreDistinctUnavailableReasons()
    {
        Assert.Multiple(() =>
        {
            var tight = AgentProfileSelector.Select(NonExperimental, Free(1.3, dedicated: 2), 8 * GiB);
            Assert.That(tight.IsAvailable, Is.False);
            Assert.That(tight.UnavailableReason, Is.EqualTo(AgentProfileUnavailableReason.InsufficientMemory));

            var linux = AgentProfileSelector.Select(NonExperimental, GpuBudgetResult.Unavailable(GpuBudgetUnavailableReason.NotWindows), 8 * GiB);
            Assert.That(linux.UnavailableReason, Is.EqualTo(AgentProfileUnavailableReason.DirectMlUnavailable), "Sem DirectML não há perfil, nem CPU.");

            var none = AgentProfileSelector.Select([], Free(16), 8 * GiB);
            Assert.That(none.UnavailableReason, Is.EqualTo(AgentProfileUnavailableReason.NoProfileInstalled));

            var experimentalOnly = AgentProfileSelector.Select([AgentModelProfiles.StandardInt4], Free(16), 8 * GiB);
            Assert.That(experimentalOnly.UnavailableReason, Is.EqualTo(AgentProfileUnavailableReason.NoProfileInstalled),
                "Só a escolha manual usa o Standard INT4 experimental.");
        });
    }

    [Test]
    public void AManualProfileIsHonouredWithAWarningWhenItDoesNotFit()
    {
        Assert.Multiple(() =>
        {
            var tooLarge = AgentProfileSelector.Select(Every, Free(5.5, dedicated: 6), 16 * GiB, "standard-fp16");
            Assert.That(tooLarge.Profile, Is.SameAs(AgentModelProfiles.StandardFp16));
            Assert.That(tooLarge.IsOverride, Is.True);
            Assert.That(tooLarge.FitsBudget, Is.False);
            Assert.That(tooLarge.ContextTokens, Is.EqualTo(8192));

            // Standard INT4 em 4096: 14571 MiB + 2 GiB de margem cabem em 17 GiB livres.
            var experimental = AgentProfileSelector.Select(Every, Free(17, dedicated: 24), 16 * GiB, "standard-int4");
            Assert.That(experimental.Profile, Is.SameAs(AgentModelProfiles.StandardInt4));
            Assert.That(experimental.FitsBudget, Is.True);
            Assert.That(experimental.ContextTokens, Is.EqualTo(4096));

            var missing = AgentProfileSelector.Select([AgentModelProfiles.Nano], Free(16), 16 * GiB, "lite");
            Assert.That(missing.UnavailableReason, Is.EqualTo(AgentProfileUnavailableReason.OverrideNotInstalled));

            var unknown = AgentProfileSelector.Select(NonExperimental, Free(16), 32 * GiB, "huge");
            Assert.That(unknown.IsOverride, Is.False, "Identificador desconhecido equivale a Automático.");
            Assert.That(unknown.Profile, Is.SameAs(AgentProfileSelector.Select(NonExperimental, Free(16), 32 * GiB).Profile));
        });
    }

    [Test]
    public void FailuresWalkTheChainFromSmallerContextToLowerProfilesAndFinallyDisableTheAgent()
    {
        var budget = Free(52, dedicated: 64);
        var selection = AgentProfileSelector.Select(NonExperimental, budget, 32 * GiB);
        var chain = new List<(string?, int)> { (selection.Profile?.Id, selection.ContextTokens) };
        while (selection.IsAvailable)
        {
            selection = AgentProfileSelector.NextAfterFailure(selection, NonExperimental, budget, 32 * GiB);
            chain.Add((selection.Profile?.Id, selection.ContextTokens));
        }
        Assert.Multiple(() =>
        {
            Assert.That(chain, Is.EqualTo(new (string?, int)[]
            {
                ("ocean-fp16", 8192), ("ocean-fp16", 4096), ("lite", 4096), ("lite", 2048), ("nano", 4096), ("nano", 2048), ("nano", 1024),
                ("nano", 512), (null, 0),
            }));
            Assert.That(selection.UnavailableReason, Is.EqualTo(AgentProfileUnavailableReason.InsufficientMemory));
            Assert.That(selection.FailureSteps, Is.EqualTo(8));
        });
    }

    [Test]
    public void AFailedManualProfileFallsBackToTheInstalledProfilesBelowIt()
    {
        var manual = AgentProfileSelector.Select(Every, Free(16), 32 * GiB, "standard-int4");
        var smaller = AgentProfileSelector.NextAfterFailure(manual, Every, Free(16), 32 * GiB);
        var lower = AgentProfileSelector.NextAfterFailure(smaller, Every, Free(16), 32 * GiB);
        Assert.Multiple(() =>
        {
            Assert.That(smaller.Profile, Is.SameAs(AgentModelProfiles.StandardInt4));
            Assert.That(smaller.ContextTokens, Is.EqualTo(4096));
            Assert.That(lower.Profile, Is.SameAs(AgentModelProfiles.Lite));
            Assert.That(lower.Downgraded, Is.True);
        });
    }
}
