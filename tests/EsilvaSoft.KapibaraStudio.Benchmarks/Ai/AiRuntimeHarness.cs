using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.AiContext;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Facts;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.Benchmarks.Ai;


/// <summary>
/// Perfil de latência da IA local por modelo × hardware × contexto × geração (fase 4, incrementos 4.5 e 4.7).
/// </summary>
/// <remarks>
/// <para><b>O que este harness mede.</b> Para cada alvo (pacote de modelo em um acelerador) e cada cenário de editor:
/// tempo de carga do pacote, montagem de contexto sob orçamento, tokenização do prompt, TTFT, tempo total,
/// tokens por segundo e working set do processo. As fases de contexto e tokenização são cronometradas
/// <em>separadamente</em> da inferência, com os mesmos componentes da Fase 3 que a produção usa
/// (<see cref="AiContextPipeline"/> e o <see cref="ICompletionPromptBuilder"/> do pacote) — não é uma reimplementação
/// nem uma segunda medição do que R42 já mediu.</para>
/// <para><b>O que este harness não mede: a interface.</b> Ele é um processo de console e não instancia Avalonia, logo
/// não existe quadro para cronometrar. O critério de aceite 10 (orçamento por quadro durante geração em CPU) só pode
/// ser fechado com o aplicativo nativo rodando; ver <see cref="AiRuntimeReport.UiFrameBudgetLimitation"/>. Declarar
/// aqui um número de quadro seria inventar evidência.</para>
/// <para><b>Fake não prova real.</b> O harness roda com qualquer <see cref="AiRuntimeSession"/>, mas o relatório
/// carrega a <see cref="AiRuntimeEvidence"/> de cada alvo. Um alvo <see cref="AiRuntimeEvidence.DeterministicFake"/>
/// mede a lógica de fila, cooldown e limite de espera, e nada mais: nenhum número dele descreve o custo de um modelo.
/// Os dois nunca são agregados juntos.</para>
/// <para><b>Como o tempo é medido.</b> <see cref="Stopwatch.GetTimestamp"/> em volta de cada fase, com
/// <see cref="WarmupRepetitions"/> execuções descartadas por cenário e <see cref="Repetitions"/> cronometradas. As
/// estatísticas (média, desvio padrão amostral, p50, p95) saem de <see cref="AiMetricSummary"/> sobre as execuções do
/// alvo inteiro; número sem desvio padrão nem máquina não é medição, e a máquina vai dentro do relatório.</para>
/// <para><b>BenchmarkDotNet não é usado aqui</b> e o motivo é o mesmo do harness da Fase 3: um job de processo
/// separado por caso carregaria pesos ONNX de novo a cada iteração, e o que domina a medição passaria a ser a carga.
/// Para o caminho quente isolado e sem pesos existe <see cref="IncrementalDecodeBenchmarks"/>.</para>
/// </remarks>
/// <param name="sessionFactory">Abre a sessão de um alvo; o harness não constrói serviço nem runtime.</param>
/// <param name="hardware">Sonda de aceleradores; a mesma da produção no caminho real, um fake no teste.</param>
/// <param name="environmentProvider">Captura o ambiente relatado; omitido, usa os metadados do runtime corrente.</param>
public sealed class AiRuntimeHarness(Func<AiRuntimeTarget, AiRuntimeSession> sessionFactory, IAiHardwareProbe hardware,
    Func<AiEvaluationEnvironment>? environmentProvider = null)
{
    private readonly Func<AiRuntimeTarget, AiRuntimeSession> _sessionFactory =
        sessionFactory ?? throw new ArgumentNullException(nameof(sessionFactory));
    private readonly IAiHardwareProbe _hardware = hardware ?? throw new ArgumentNullException(nameof(hardware));
    private readonly Func<AiEvaluationEnvironment> _environmentProvider = environmentProvider ?? AiEvaluationEnvironment.Current;

    /// <summary>Execuções descartadas por cenário antes de cronometrar; absorvem JIT, primeiro toque e warmup do provider.</summary>
    public int WarmupRepetitions { get; init; } = 1;

    /// <summary>Execuções cronometradas por cenário.</summary>
    public int Repetitions { get; init; } = 5;

    /// <summary>Origem da evidência dos alvos desta execução.</summary>
    public AiRuntimeEvidence Evidence { get; init; } = AiRuntimeEvidence.RealModel;

    /// <summary>Aceleradores que o runtime desta compilação relata nesta máquina.</summary>
    public Task<IReadOnlyList<AiHardwareDevice>> DetectHardwareAsync(CancellationToken cancellationToken = default) =>
        _hardware.GetAvailableHardwareAsync(cancellationToken);

    /// <summary>
    /// Cruza pacotes com os aceleradores realmente disponíveis. Um acelerador que a sonda não reporta não vira alvo:
    /// medir o que não existe produziria uma linha de recusa disfarçada de resultado.
    /// </summary>
    /// <param name="packages">Pares (identificador, caminho absoluto) dos pacotes a medir.</param>
    /// <param name="devices">Aceleradores relatados pela sonda.</param>
    public static IReadOnlyList<AiRuntimeTarget> SelectTargets(IReadOnlyList<(string Id, string Path)> packages,
        IReadOnlyList<AiHardwareDevice> devices)
    {
        ArgumentNullException.ThrowIfNull(packages);
        ArgumentNullException.ThrowIfNull(devices);
        var modes = devices.Where(device => device.IsAvailable)
            .Select(device => device.Kind)
            .Where(kind => kind != AiAccelerationMode.Auto)
            .Distinct()
            .OrderBy(kind => kind)
            .ToArray();
        if (modes.Length == 0) modes = [AiAccelerationMode.Cpu];
        return [.. packages.SelectMany(package => modes.Select(mode => new AiRuntimeTarget(package.Id, package.Path, mode)))];
    }

    /// <summary>Mede a matriz inteira e agrega o relatório.</summary>
    /// <param name="targets">Alvos a medir.</param>
    /// <param name="scenarios">Cenários de editor.</param>
    /// <param name="cancellationToken">Cancelamento cooperativo.</param>
    public async Task<AiRuntimeReport> RunAsync(IReadOnlyList<AiRuntimeTarget> targets, IReadOnlyList<AiRuntimeScenario> scenarios,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(targets);
        ArgumentNullException.ThrowIfNull(scenarios);
        var reports = new List<AiRuntimeTargetReport>(targets.Count);
        foreach (var target in targets)
        {
            cancellationToken.ThrowIfCancellationRequested();
            reports.Add(await RunTargetAsync(target, scenarios, cancellationToken).ConfigureAwait(false));
        }
        return new()
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            Repetitions = Math.Max(1, Repetitions),
            WarmupRepetitions = Math.Max(0, WarmupRepetitions),
            Environment = _environmentProvider(),
            DetectedHardware = await DetectHardwareAsync(cancellationToken).ConfigureAwait(false),
            Scenarios = [.. scenarios.Select(scenario => scenario.Id)],
            Targets = reports
        };
    }

    /// <summary>Mede um alvo: carrega o pacote uma vez e percorre os cenários.</summary>
    public async Task<AiRuntimeTargetReport> RunTargetAsync(AiRuntimeTarget target, IReadOnlyList<AiRuntimeScenario> scenarios,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(scenarios);
        var measurements = new List<AiRuntimeMeasurement>();
        await using var session = _sessionFactory(target);
        var settings = target.Settings(scenarios.Count == 0 ? 2048 : scenarios[0].ContextTokens,
            scenarios.Count == 0 ? 32 : scenarios[0].MaximumTokens);

        LocalModelDefinition model;
        var startedLoad = Stopwatch.GetTimestamp();
        try
        {
            model = await session.Models.LoadModelAsync(LocalModelRole.Autocomplete, settings, cancellationToken).ConfigureAwait(false);
        }
        catch (LocalModelUnavailableException ex)
        {
            return AiRuntimeTargetReport.Aggregate(target, Evidence, "", Milliseconds(startedLoad), System.Environment.WorkingSet,
                System.Environment.WorkingSet,
                [new() { TargetId = target.Id, ScenarioId = "(carga)", Repetition = 0, Outcome = AiRuntimeOutcome.Refused, Message = ex.Message }]);
        }
        var loadMilliseconds = Milliseconds(startedLoad);
        var workingSetAfterLoad = System.Environment.WorkingSet;
        var peak = workingSetAfterLoad;

        var tokenizer = session.TokenizerFactory(model);
        var context = new AiContextPipeline(AiContextContractResolver.Resolve(model.Metadata), new TokenizerTokenCounter(tokenizer),
            new TokenRatioEstimator(), new TokenizedBlockCache(tokenizer, new TokenizerBoundaryOracle(tokenizer)));

        foreach (var scenario in scenarios)
        {
            for (var warmup = 0; warmup < Math.Max(0, WarmupRepetitions); warmup++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await MeasureAsync(session, target, model, context, tokenizer, scenario, -1, cancellationToken).ConfigureAwait(false);
            }
            for (var repetition = 0; repetition < Math.Max(1, Repetitions); repetition++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var measurement = await MeasureAsync(session, target, model, context, tokenizer, scenario, repetition, cancellationToken)
                    .ConfigureAwait(false);
                measurements.Add(measurement);
                peak = Math.Max(peak, measurement.WorkingSetBytes);
            }
        }

        var provider = session.Models.Status.Provider ?? measurements.Select(m => m.Provider).FirstOrDefault(p => p.Length > 0) ?? "";
        return AiRuntimeTargetReport.Aggregate(target, Evidence, provider, loadMilliseconds, workingSetAfterLoad, peak, measurements);
    }

    /// <summary>
    /// Um caso: contexto, tokenização e geração, cada fase com o próprio cronômetro. O pedido sai como
    /// <see cref="AiRequestPriority.Interactive"/> porque é o que <c>Ctrl+;</c> faz.
    /// </summary>
    private static async Task<AiRuntimeMeasurement> MeasureAsync(AiRuntimeSession session, AiRuntimeTarget target, LocalModelDefinition model,
        AiContextPipeline context, ITokenizer tokenizer, AiRuntimeScenario scenario, int repetition, CancellationToken cancellationToken)
    {
        var settings = target.Settings(scenario.ContextTokens, scenario.MaximumTokens);
        var cost = model.PromptFormat is LocalModelPromptFormats.QwenFim or LocalModelPromptFormats.DeepSeekCoderFim
            ? AiPromptFormatCost.QwenFim(scenario.MaximumTokens)
            : new AiPromptFormatCost(0, 0, scenario.MaximumTokens);

        var startedContext = Stopwatch.GetTimestamp();
        var prompt = context.Build(new(scenario.ToSnapshot(), settings, scenario.ContextTokens, cost));
        var contextMicroseconds = Microseconds(startedContext);
        if (!prompt.Success)
            return new()
            {
                TargetId = target.Id, ScenarioId = scenario.Id, Repetition = repetition, Outcome = AiRuntimeOutcome.BudgetExhausted,
                ContextMicroseconds = contextMicroseconds, WorkingSetBytes = System.Environment.WorkingSet,
                Message = prompt.Failure.ToString()
            };

        IReadOnlyList<int>? promptTokens = null;
        var tokenizationMicroseconds = 0d;
        if (session.PromptBuilder is { } builder)
        {
            var startedTokenization = Stopwatch.GetTimestamp();
            try { promptTokens = builder.Build(prompt.Prefix, prompt.Suffix, scenario.ContextTokens, tokenizer); }
            catch (InvalidDataException) { promptTokens = null; }
            tokenizationMicroseconds = Microseconds(startedTokenization);
        }

        var request = new ModelGenerationRequest(prompt.Prefix, prompt.Suffix, scenario.ContextTokens, scenario.MaximumTokens)
        {
            Temperature = model.Metadata?.Autocomplete.Temperature ?? 0,
            PromptTokens = promptTokens
        };

        var startedGeneration = Stopwatch.GetTimestamp();
        double? observedFirstText = null;
        GeneratedChunk? last = null;
        try
        {
            await foreach (var chunk in session.Models.StreamAsync(LocalModelRole.Autocomplete, settings, _ => request,
                AiRequestPriority.Interactive, AiModelLoadPolicy.LoadedOnly, cancellationToken).ConfigureAwait(false))
            {
                if (observedFirstText is null && chunk.Text.Length > 0) observedFirstText = Milliseconds(startedGeneration);
                if (chunk.IsFinal) last = chunk;
            }
        }
        catch (LocalModelUnavailableException ex)
        {
            return new()
            {
                TargetId = target.Id, ScenarioId = scenario.Id, Repetition = repetition, Outcome = AiRuntimeOutcome.Refused,
                PromptTokens = prompt.AuthorizedTokens, ContextMicroseconds = contextMicroseconds,
                TokenizationMicroseconds = tokenizationMicroseconds, TotalMilliseconds = Milliseconds(startedGeneration),
                WorkingSetBytes = System.Environment.WorkingSet, Message = ex.Message
            };
        }
        var total = Milliseconds(startedGeneration);

        return new()
        {
            TargetId = target.Id,
            ScenarioId = scenario.Id,
            Repetition = repetition,
            Outcome = (last?.GeneratedTokens ?? 0) > 0 ? AiRuntimeOutcome.Generated : AiRuntimeOutcome.Empty,
            PromptTokens = prompt.AuthorizedTokens,
            GeneratedTokens = last?.GeneratedTokens ?? 0,
            ContextMicroseconds = contextMicroseconds,
            TokenizationMicroseconds = tokenizationMicroseconds,
            TimeToFirstTokenMilliseconds = last?.TimeToFirstToken?.TotalMilliseconds,
            ObservedFirstTextMilliseconds = observedFirstText ?? total,
            TotalMilliseconds = total,
            TokensPerSecond = DecodeRate(last),
            WorkingSetBytes = System.Environment.WorkingSet,
            Provider = last?.Provider ?? ""
        };
    }

    /// <summary>
    /// Tokens por segundo do trecho de decode: os tokens depois do primeiro, sobre o tempo depois do primeiro. É a
    /// mesma conta de <c>LocalAiModelService.TokensPerSecond</c> — separar prefill de decode é o que impede um TTFT
    /// alto de ser lido como modelo lento a gerar.
    /// </summary>
    private static double? DecodeRate(GeneratedChunk? chunk)
    {
        if (chunk is null || chunk.GeneratedTokens <= 0) return null;
        if (chunk.GeneratedTokens >= 2 && chunk.TimeToFirstToken is { } first && chunk.Elapsed > first)
            return (chunk.GeneratedTokens - 1) / (chunk.Elapsed - first).TotalSeconds;
        return chunk.Elapsed > TimeSpan.Zero ? chunk.GeneratedTokens / chunk.Elapsed.TotalSeconds : null;
    }

    private static double Microseconds(long started) => Stopwatch.GetElapsedTime(started).TotalMicroseconds;

    private static double Milliseconds(long started) => Stopwatch.GetElapsedTime(started).TotalMilliseconds;
}
