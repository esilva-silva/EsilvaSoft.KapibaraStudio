using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Channels;
using System.Text.Json;
using System.Globalization;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntimeGenAI;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;

/// <summary>Native calls run on a worker. The model service serializes initialization, generation and disposal.</summary>
public sealed class OnnxLocalModelRuntime(IAutocompleteDiagnostics? diagnostics = null, IAiHardwareProbe? hardware = null,
    ILocalModelFileAccess? fileAccess = null, IReadOnlyList<IModelAdapter>? adapters = null,
    IProcessMemorySnapshot? processMemory = null, bool allowUnvalidatedPrefixCache = false) : ILocalModelRuntime
{
    private readonly ILocalModelFileAccess _fileAccess = fileAccess ?? throw new ArgumentNullException(nameof(fileAccess));
    private readonly IReadOnlyList<IModelAdapter> _adapters = adapters ?? ModelAdapters.CreateDefault(fileAccess ?? throw new ArgumentNullException(nameof(fileAccess)));
    // Zero lets ORT choose physical cores; a fixed two-thread cap starves large decoders.
    private const string SessionOverlay = "{\"model\":{\"decoder\":{\"session_options\":{\"intra_op_num_threads\":0,\"inter_op_num_threads\":1,\"log_severity_level\":4}}}}";
    private static readonly AiProviderCandidate CpuCandidate = new(AiAccelerationMode.Cpu, "CPU", "cpu", null);
    private Model? _model;
    private ITokenizer? _tokenizer;
    private IChatPromptFormatter? _chatPromptFormatter;
    private ICompletionPromptBuilder _promptBuilder = new QwenFimPromptBuilder();
    private IReadOnlySet<int> _stops = new HashSet<int>();
    private AiProviderCandidate _provider = CpuCandidate;
    private AiExecutionPlan? _plan;
    private int _contextLength;
    private LocalModelDefinition? _definition;
    private AutocompleteSettings? _settings;
    private bool _fellBack;
    private LocalModelRuntimeInfo? _info;
    private Func<string, string> _localize = static key => key;
    private readonly PrefixSessionCache<Generator> _prefixSessions = new(reason =>
        EsilvaSoft.KapibaraStudio.Autocomplete.Core.AutocompleteMetrics.PrefixCacheInvalidations.Add(1,
            new KeyValuePair<string, object?>("reason", reason)));

    public LocalModelRuntimeInfo? RuntimeInfo => _info;

    public void SetLocalization(Func<string, string> localize) => _localize = localize ?? throw new ArgumentNullException(nameof(localize));

    private string L(string key, string fallback, params object?[] args)
    {
        var format = _localize(key);
        return string.Format(CultureInfo.CurrentCulture, string.Equals(format, key, StringComparison.Ordinal) ? fallback : format, args);
    }

    public Task InitializeAsync(LocalModelDefinition model, AutocompleteSettings settings, CancellationToken cancellationToken = default) =>
        InitializeAsync(model, settings, null, cancellationToken);

    public Task InitializeAsync(LocalModelDefinition model, AutocompleteSettings settings, IProgress<string>? progress, CancellationToken cancellationToken = default) => Task.Run(async () =>
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(settings);
        cancellationToken.ThrowIfCancellationRequested();
        var adapter = ModelAdapters.For(model, _adapters);
        Release();
        _definition = model;
        _settings = settings;
        _fellBack = false;
        _info = null;
        _promptBuilder = adapter.CreatePromptBuilder();
        OrtEnv.Instance().DisableTelemetryEvents();
        Utils.DisableTelemetryEvents();
        using (var file = _fileAccess.OpenRead(Path.Combine(model.Path, "genai_config.json")))
        using (var json = JsonDocument.Parse(file))
        {
            var modelConfig = json.RootElement.GetProperty("model");
            _contextLength = modelConfig.TryGetProperty("context_length", out var contextLength)
                && contextLength.ValueKind == JsonValueKind.Number
                && contextLength.TryGetInt32(out var parsedContext)
                && parsedContext is >= 64 and <= 1_048_576
                ? parsedContext
                : LocalModelDefinition.ConservativeContextLength;
        }
        diagnostics?.Record("provider.devices.detecting");
        IReadOnlyList<AiHardwareDevice> devices = settings.DewRoute is { IsCpu: true }
            ? [new(AiAccelerationMode.Cpu, "CPU", "CPU", true)]
            : hardware is null ? OnnxHardwareProbe.Detect() : await hardware.GetAvailableHardwareAsync(cancellationToken).ConfigureAwait(false);
        diagnostics?.Record("provider.devices.detected");
        if (model.IsHtpPipeline) OnnxHardwareProbe.RequireHtpPlatform();
        var plan = AiProviderSelector.Plan(settings, devices, model);
        _plan = plan;
        for (var index = 0; index < plan.Candidates.Count; index++)
        {
            var candidate = plan.Candidates[index];
            cancellationToken.ThrowIfCancellationRequested();
            progress?.Report(candidate.Kind == AiAccelerationMode.Cpu ? L("aiInitializingCpu", "Inicializando CPU — {0}…", model.Name)
                : L("aiInitializingHardware", "Inicializando {0} ({1}) — {2}…", LocalAiStatusFormatter.HardwareLabel(candidate.Kind, _localize), candidate.Provider, model.Name));
            var watch = Stopwatch.StartNew();
            try
            {
                await LoadAsync(candidate, adapter, model, cancellationToken).ConfigureAwait(false);
                _provider = candidate;
                _fellBack = index > 0;
                _info = new(candidate.Kind, candidate.Provider, candidate.Device, watch.Elapsed) { ProcessMemoryBytes = processMemory?.GetWorkingSetBytes(), UsedFallback = _fellBack };
                diagnostics?.Record("model.ready", candidate.GenAiName, watch.Elapsed);
                cancellationToken.ThrowIfCancellationRequested();
                return;
            }
            catch (Exception ex) when (candidate.Kind != AiAccelerationMode.Cpu && !cancellationToken.IsCancellationRequested && ex is not LocalModelLoadException)
            {
                Release();
                if (plan.AllowFallback && index < plan.Candidates.Count - 1)
                {
                    diagnostics?.Record("provider.fallback", candidate.GenAiName + " → " + plan.Candidates[index + 1].GenAiName);
                    continue;
                }
                diagnostics?.Record("provider.load.failed", candidate.GenAiName);
                throw new AiProviderUnavailableException(candidate.Kind, Reason(candidate, ex), ex);
            }
            catch { Release(); throw; }
        }
    }, cancellationToken);

    public async Task<ModelGenerationResult> GenerateAsync(ModelGenerationRequest request, CancellationToken cancellationToken = default)
    {
        try { return await CollectAsync(request, cancellationToken).ConfigureAwait(false); }
        catch (OnnxRuntimeGenAIException ex) when (_provider.Kind != AiAccelerationMode.Cpu && !cancellationToken.IsCancellationRequested)
        {
            // Nada foi entregue a ninguém no modo não streaming, então repetir o pedido inteiro na CPU é seguro.
            await RecoverOnCpuAsync(ex, cancellationToken).ConfigureAwait(false);
            return await CollectAsync(request, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Streaming real: um pedaço por token que fecha texto, decodificado uma única vez. Abandonar a enumeração cancela
    /// a sessão nativa e descarta o gerador antes de devolver o controle.
    /// </summary>
    public async IAsyncEnumerable<GeneratedChunk> StreamAsync(ModelGenerationRequest request, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var enumerator = StreamCoreAsync(request, cancellationToken).GetAsyncEnumerator(cancellationToken);
        var emitted = false;
        OnnxRuntimeGenAIException? accelerated = null;
        try
        {
            while (true)
            {
                GeneratedChunk chunk;
                try
                {
                    if (!await enumerator.MoveNextAsync().ConfigureAwait(false)) break;
                    chunk = enumerator.Current;
                }
                // Depois do primeiro pedaço entregue, reiniciar na CPU duplicaria texto já exibido: a falha sobe.
                catch (OnnxRuntimeGenAIException ex) when (!emitted && request.AllowAccelerationFallback && _provider.Kind != AiAccelerationMode.Cpu && !cancellationToken.IsCancellationRequested)
                {
                    accelerated = ex;
                    break;
                }
                emitted = true;
                yield return chunk;
            }
        }
        finally { await enumerator.DisposeAsync().ConfigureAwait(false); }
        if (accelerated is null) yield break;
        await RecoverOnCpuAsync(accelerated, cancellationToken).ConfigureAwait(false);
        await foreach (var chunk in StreamCoreAsync(request, cancellationToken).ConfigureAwait(false)) yield return chunk;
    }

    /// <summary>O modo não streaming é o streaming concatenado: uma única implementação de geração, sem caminho paralelo.</summary>
    private async Task<ModelGenerationResult> CollectAsync(ModelGenerationRequest request, CancellationToken cancellationToken)
    {
        var text = new StringBuilder();
        GeneratedChunk? last = null;
        await foreach (var chunk in StreamCoreAsync(request, cancellationToken).ConfigureAwait(false))
        {
            text.Append(chunk.Text);
            last = chunk;
        }
        var final = last ?? throw new InvalidOperationException(L("aiGenerationWithoutFinalChunk", "Geração encerrada sem pedaço final."));
        return new ModelGenerationResult(text.ToString(), final.GeneratedTokens, final.Elapsed, final.Provider, final.IsComplete, final.UsedCpuFallback)
            { TimeToFirstToken = final.TimeToFirstToken, PrefixCacheReusedTokens = final.PrefixCacheReusedTokens };
    }

    /// <summary>Recarrega na CPU depois de uma falha do provider acelerado, ou converte a falha quando não há fallback.</summary>
    private async Task RecoverOnCpuAsync(OnnxRuntimeGenAIException exception, CancellationToken cancellationToken)
    {
        var definition = _definition ?? throw new InvalidOperationException(L("aiModelNotInitialized", "Modelo não inicializado."));
        var settings = _settings ?? throw new InvalidOperationException(L("aiModelNotInitialized", "Modelo não inicializado."));
        var failed = _provider;
        if (_plan is not { AllowFallback: true } plan || !plan.Candidates.Any(candidate => candidate.Kind == AiAccelerationMode.Cpu))
        {
            // Explicit hardware: report the accelerated failure instead of silently continuing on CPU.
            diagnostics?.Record("provider.generation.failed", failed.GenAiName);
            throw new AiProviderUnavailableException(failed.Kind, Reason(failed, exception), exception);
        }
        diagnostics?.Record("provider.fallback", failed.GenAiName + " → cpu (geração)");
        // Keep the recovered CPU session loaded so the accelerated failure is not repeated on every keystroke.
        await InitializeAsync(definition, settings with { Acceleration = AiAccelerationMode.Cpu, ExecutionProvider = AiExecutionProvider.Auto }, cancellationToken).ConfigureAwait(false);
        _fellBack = true;
        _info = _info is null ? null : _info with { UsedFallback = true };
    }

    private static int _pendingDewGpu;

    private async Task LoadAsync(AiProviderCandidate candidate, IModelAdapter adapter, LocalModelDefinition model,
        CancellationToken cancellationToken)
    {
        var route = _settings?.DewRoute;
        if (route is { IsCpu: false })
        {
            if (Interlocked.CompareExchange(ref _pendingDewGpu, 1, 0) != 0)
                throw new TimeoutException("A inicialização anterior do DirectML ainda não terminou.");
            // The native constructor has no cancellation API. Its worker owns Config until it returns.
            var creation = Task.Run(() => CreateModel(candidate, model, route), CancellationToken.None);
            try
            {
                _model = await creation.WaitAsync(TimeSpan.FromSeconds(30), cancellationToken).ConfigureAwait(false);
                Volatile.Write(ref _pendingDewGpu, 0);
            }
            catch
            {
                _ = ReleaseLateModelAsync(creation);
                throw;
            }
        }
        else _model = CreateModel(candidate, model, route);
        InitializeTokenizer(adapter, model);
    }

    private static async Task ReleaseLateModelAsync(Task<Model> creation)
    {
        try { (await creation.ConfigureAwait(false)).Dispose(); }
        catch (Exception) { /* The caller already received the native failure or timeout. */ }
        finally { Volatile.Write(ref _pendingDewGpu, 0); }
    }

    private Model CreateModel(AiProviderCandidate candidate, LocalModelDefinition model, DewExecution? execution)
    {
        diagnostics?.Record("provider.config.creating");
        using (var config = new Config(model.Path))
        {
            diagnostics?.Record("provider.config.created");
            if (!model.IsHtpPipeline)
            {
                diagnostics?.Record("provider.clearing");
                config.ClearProviders();
                if (candidate.GenAiName != CpuCandidate.GenAiName)
                {
                    diagnostics?.Record("provider.appending");
                    config.AppendProvider(candidate.GenAiName);
                    diagnostics?.Record("provider.appended");
                }
                diagnostics?.Record("provider.overlaying");
                config.Overlay(SessionOverlay);
                if (execution is { } route)
                {
                    if (!route.IsCpu)
                    {
                        var gpu = new DxgiGpuMemoryBudgetProbe().Enumerate().SingleOrDefault(g => g.DeviceKey == route.Key)
                            ?? throw new AiProviderUnavailableException(AiAccelerationMode.Gpu, "Adaptador DirectML indisponível.");
                        config.SetDecoderProviderOptionsHardwareVendorId("dml", gpu.VendorId);
                        config.SetDecoderProviderOptionsHardwareDeviceId("dml", gpu.DeviceId);
                        config.SetProviderOption("dml", "enable_graph_capture", route.CaptureGraph ? "1" : "0");
                    }
                    config.Overlay(JsonSerializer.Serialize(new
                    {
                        model = new { decoder = new { session_options = new { intra_op_num_threads = route.CpuThreads } } },
                        search = new { past_present_share_buffer = !route.IsCpu && route.ShareBuffer }
                    }));
                }
            }
            diagnostics?.Record("provider.model.creating");
            var created = new Model(config);
            diagnostics?.Record("provider.model.created");
            return created;
        }
    }

    private void InitializeTokenizer(IModelAdapter adapter, LocalModelDefinition model)
    {
        try
        {
            _tokenizer = adapter.CreateTokenizer(_model!, model.Path);
            _chatPromptFormatter = adapter.CreateChatPromptFormatter(_tokenizer, model.Path, model.Metadata);
            if (_chatPromptFormatter is null) _ = _promptBuilder.Build("", "", 64, _tokenizer);
            _stops = adapter.GetStopTokens(_tokenizer);
        }
        catch (Exception ex)
        {
            diagnostics?.Record("tokenizer.load.failed", ex.GetType().Name);
            throw new LocalModelLoadException(LocalModelLoadStage.Tokenizer, L("aiTokenizerIncompatible", "Tokenizer incompatível com este modelo."), ex);
        }
    }

    /// <summary>
    /// Geração de verdade. O laço nativo roda numa thread de trabalho e publica pedaços num canal; o iterador só lê.
    /// A decodificação é incremental: cada token é decodificado uma vez, e não a sequência inteira a cada passo.
    /// </summary>
    private async IAsyncEnumerable<GeneratedChunk> StreamCoreAsync(ModelGenerationRequest request, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();
        var model = _model ?? throw new InvalidOperationException(L("aiModelNotInitialized", "Modelo não inicializado."));
        var tokenizer = _tokenizer ?? throw new InvalidOperationException(L("aiTokenizerNotInitialized", "Tokenizer não inicializado."));
        var input = BuildPrompt(request, tokenizer);
        if (_definition?.IsHtpPipeline == true) ValidateHtpBudget(input.Length, request.MaximumTokens);
        var channel = Channel.CreateUnbounded<GeneratedChunk>(new UnboundedChannelOptions { SingleReader = true, SingleWriter = true });
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, request.PrefixCache?.SessionLifetime ?? default);
        var token = linked.Token;
        var worker = Task.Run(() =>
        {
            try { Generate(model, tokenizer, request, input, channel.Writer, token); }
            finally { channel.Writer.TryComplete(); }
        }, CancellationToken.None);
        var finalDelivered = false;
        try
        {
            await foreach (var chunk in channel.Reader.ReadAllAsync(cancellationToken).ConfigureAwait(false))
            {
                // ReadAllAsync pode drenar itens já enfileirados sem verificar novamente o cancelamento.
                // Não entregar tokens/final depois de Esc, mesmo quando o trabalhador já terminou.
                token.ThrowIfCancellationRequested();
                finalDelivered |= chunk.IsFinal;
                yield return chunk;
            }
            await worker.ConfigureAwait(false);
        }
        finally
        {
            // Abandono da enumeração ou cancelamento: encerra a sessão nativa e espera o gerador ser liberado.
            // O consumidor pode encerrar ao receber o final. Nesse caso só aguardamos a limpeza,
            // preservando a sessão válida; abandono/cancelamento antes do final sempre invalida.
            if (!finalDelivered) await linked.CancelAsync().ConfigureAwait(false);
            try { await worker.ConfigureAwait(false); }
            catch (OperationCanceledException) { diagnostics?.Record("generation.stopped", cancellationToken.IsCancellationRequested ? "cancelado" : "abandonado"); }
            // Qualquer outra falha do trabalhador já subiu pelo laço acima; aqui ela seria a mesma exceção duas vezes.
            catch (Exception) { }
            var cancelled = cancellationToken.IsCancellationRequested || request.PrefixCache?.SessionLifetime.IsCancellationRequested == true;
            if ((!finalDelivered || cancelled || worker.IsFaulted) && request.PrefixCache is { } cache)
                _prefixSessions.InvalidateSession(PrefixReusePolicy.SessionKey(request), worker.IsFaulted ? "failure" : cancelled ? "cancelled" : "abandoned");
        }
    }

    /// <summary>Prompt exato: ids fornecidos pelo chamador quando existirem, senão o formato FIM do adapter.</summary>
    private int[] BuildPrompt(ModelGenerationRequest request, ITokenizer tokenizer)
    {
        if (request.MaximumTokens < 1) throw new LocalModelContextException(L("aiContextWindowInsufficient", "Janela de contexto insuficiente."));
        if (_definition?.IsHtpPipeline == true && request.MaximumTokens > 32)
            throw new LocalModelContextException("O pipeline HTP permite até 32 tokens por geração.");
        if (request.ChatPrompt is { } chat)
        {
            if (request.PromptTokens is not null) throw new InvalidOperationException("Escolha um único formato de prompt.");
            var formatter = _chatPromptFormatter ?? throw new NotSupportedException("Este modelo não oferece template de chat.");
            var chatTokens = formatter.RenderTokens(chat).ToArray();
            var availableTokens = WindowOf(request) - request.MaximumTokens;
            if (_settings?.DewRoute is not null && chatTokens.Length > availableTokens)
            {
                // Remove complete older exchanges, retaining system instructions and the entire current tool chain.
                var removed = 0;
                while (removed < chat.PreviousMessages && chatTokens.Length > availableTokens)
                {
                    do { removed++; } while (removed < chat.PreviousMessages && chat.Messages[removed + 1].Role != "user");
                    var shorter = chat.Messages.Take(1).Concat(chat.Messages.Skip(removed + 1)).ToArray();
                    chatTokens = formatter.RenderTokens(chat with { Messages = shorter }).ToArray();
                }
                if (chatTokens.Length > availableTokens && chat.ToolsJson is { Length: > 2 } json)
                {
                    var tools = System.Text.Json.Nodes.JsonNode.Parse(json)!.AsArray();
                    foreach (var tool in tools) tool?["function"]?.AsObject().Remove("description");
                    chatTokens = formatter.RenderTokens(chat with
                    {
                        Messages = chat.Messages.Take(1).Concat(chat.Messages.Skip(removed + 1)).ToArray(),
                        ToolsJson = tools.ToJsonString()
                    }).ToArray();
                }
            }
            if (chatTokens.Length > availableTokens)
                throw new LocalModelContextException(L("aiContextExceedsWindow", "O contexto completo excede a janela do modelo."));
            return chatTokens;
        }
        if (request.PromptTokens is { Count: > 0 } supplied)
        {
            var tokens = supplied.ToArray();
            if (tokens.Length + request.MaximumTokens > WindowOf(request)) throw new LocalModelContextException(L("aiContextExceedsWindow", "O contexto completo excede a janela do modelo."));
            return tokens;
        }
        var available = WindowOf(request) - request.MaximumTokens;
        if (_definition?.IsHtpPipeline == true) available = available / 32 * 32;
        var context = Math.Min(request.ContextTokens, available);
        if (context < 4) throw new LocalModelContextException(L("aiContextWindowInsufficient", "Janela de contexto insuficiente."));
        if (request.RequireFullContext && tokenizer.Encode(request.Prefix).Count + tokenizer.Encode(request.Suffix).Count + 4 > context)
            throw new LocalModelContextException(L("aiContextExceedsWindow", "O contexto completo excede a janela do modelo."));
        return _promptBuilder.Build(request.Prefix, request.Suffix, context, tokenizer).ToArray();
    }

    /// <summary>Window of this request: the model's, lowered by a caller ceiling such as an agent profile's <c>max_length</c>.</summary>
    private int WindowOf(ModelGenerationRequest request) =>
        request.MaxLength is { } ceiling and > 0 ? Math.Min(_contextLength, ceiling) : _contextLength;

    public static void ValidateHtpBudget(int promptTokens, int maximumTokens)
    {
        if (maximumTokens is < 1 or > 32)
            throw new LocalModelContextException("O pipeline HTP permite de 1 a 32 tokens por geração.");
        if (promptTokens < 1 || promptTokens > 2048
            || ((promptTokens + 31) / 32 * 32) + maximumTokens > 2048)
            throw new LocalModelContextException("O prompt com padding excede a janela HTP de 2048 tokens.");
    }

    /// <summary>Parada por texto: o sufixo do editor (como antes) mais as sequências que o chamador declarar.</summary>
    private static string[] StopTexts(ModelGenerationRequest request) =>
        (request.Suffix.Length >= 2 ? new[] { request.Suffix } : [])
        .Concat(request.StopSequences?.Where(stop => !string.IsNullOrEmpty(stop)) ?? [])
        .Distinct(StringComparer.Ordinal).ToArray();

    private void Generate(Model model, ITokenizer tokenizer, ModelGenerationRequest request, int[] input,
        ChannelWriter<GeneratedChunk> writer, CancellationToken cancellationToken)
    {
        // Marcadores de parada são calculados uma única vez na inicialização; nada aqui os recalcula por token.
        var stops = _stops;
        var stopTexts = StopTexts(request);
        var window = stopTexts.Length == 0 ? 0 : stopTexts.Max(stop => stop.Length) - 1;
        var cache = request.PrefixCache;
        var reuse = PrefixReusePolicy.IsEligible(_provider.Kind, request, _settings?.PrefixCacheMode,
            _definition?.Metadata?.CpuPrefixCacheValidated == true, allowUnvalidatedPrefixCache);
        var cacheContextLength = Math.Min(WindowOf(request), Math.Max(request.ContextTokens, input.Length + request.MaximumTokens));
        using var parameters = new GeneratorParams(model);
        parameters.SetSearchOption("max_length", _definition?.IsHtpPipeline == true ? 2048 : reuse ? cacheContextLength : input.Length + request.MaximumTokens);
        parameters.SetSearchOption("do_sample", request.Temperature > 0);
        if (request.Temperature > 0) parameters.SetSearchOption("temperature", request.Temperature);
        if (request.TopP is { } topP && double.IsFinite(topP) && topP is > 0 and <= 1) parameters.SetSearchOption("top_p", topP);
        if (request.TopK is { } topK && topK > 0) parameters.SetSearchOption("top_k", topK);
        if (request.Seed is { } seed) parameters.SetSearchOption("random_seed", seed);
        using var session = reuse ? _prefixSessions.Acquire(PrefixReusePolicy.SessionKey(request), _settings!.PrefixCacheMaxSessions,
            cacheContextLength, () => new Generator(model, parameters), cache!.SessionLifetime) : null;
        using var transient = session is null ? new Generator(model, parameters) : null;
        var generator = session?.Generator ?? transient!;
        // Bloco mínimo reprocessado e teto do chamador: ver PrefixSessionCache.ReusableTokensForPrompt.
        var reused = session is null ? 0 : PrefixSessionCache<Generator>.ReusableTokensForPrompt(session.Tokens, input, cache?.CapTokens);
        using var decoder = tokenizer.CreateIncrementalDecoder();
        var watch = Stopwatch.StartNew();
        TimeSpan? firstToken = null;
        var generated = 0;
        var stopped = false;
        var registration = cancellationToken.Register(() =>
        {
            try { generator.SetRuntimeOption("terminate_session", "1"); }
            catch (Exception) { diagnostics?.Record("generation.cancel.failed"); }
        });
        try
        {
            if (session is not null && session.Tokens.Length > 0) generator.RewindTo((ulong)reused);
            generator.AppendTokens(input.AsSpan(reused).ToArray());
            var previousCount = input.Length;
            var tail = "";
            for (var i = 0; i < request.MaximumTokens && !generator.IsDone(); i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                generator.GenerateNextToken();
                if (!GeneratedTokenReader.TryRead(generator.GetSequence(0), previousCount, out var id))
                { stopped = true; break; }
                previousCount++;
                if (generated == 0) diagnostics?.Record("provider.generation.first-token");
                firstToken ??= watch.Elapsed;
                if (stops.Contains(id)) { stopped = true; break; }
                generated++;
                var piece = decoder.Append(id);
                // Empty text still carries a token boundary (UTF-8 fragments and reasoning delimiters).
                writer.TryWrite(new GeneratedChunk(piece, generated, false) { TokenId = id });
                if (stopTexts.Length == 0) continue;
                // Só a cauda importa: uma ocorrência nova termina dentro do pedaço recém-decodificado.
                tail += piece;
                if (Array.Exists(stopTexts, stop => tail.Contains(stop, StringComparison.Ordinal))) { stopped = true; break; }
                if (tail.Length > window) tail = tail[^window..];
            }
            cancellationToken.ThrowIfCancellationRequested();
            if (session is not null) session.Tokens = input;
            EsilvaSoft.KapibaraStudio.Autocomplete.Core.AutocompleteMetrics.PrefixCacheReusedTokens.Record(reused);
            if (session is not null)
            {
                var outcome = new KeyValuePair<string, object?>("outcome", reused > 0 ? "hit" : "miss");
                EsilvaSoft.KapibaraStudio.Autocomplete.Core.AutocompleteMetrics.PrefixCacheLookup.Add(1, outcome);
                if (firstToken is { } ttft)
                    EsilvaSoft.KapibaraStudio.Autocomplete.Core.AutocompleteMetrics.PrefixCacheTimeToFirstToken.Record(ttft.TotalMilliseconds, outcome);
            }
            writer.TryWrite(new GeneratedChunk(decoder.Flush(), generated, true)
            {
                Elapsed = watch.Elapsed, TimeToFirstToken = firstToken, Provider = _provider.GenAiName,
                IsComplete = generated < request.MaximumTokens || stopped, UsedCpuFallback = _fellBack,
                PrefixCacheReusedTokens = reused
            });
        }
        catch
        {
            if (session is not null)
            {
                _prefixSessions.Invalidate(session, cancellationToken.IsCancellationRequested ? "cancelled" : "failure");
            }
            cancellationToken.ThrowIfCancellationRequested();
            throw;
        }
        finally
        {
            // Dispose the callback before touching or disposing its generator; recover the reusable session.
            registration.Dispose();
            if (cancellationToken.IsCancellationRequested)
            {
                if (session is not null) _prefixSessions.Invalidate(session, "cancelled");
                generator.SetRuntimeOption("terminate_session", "0");
            }
        }
    }

    /// <summary>Load and execution errors describe providers and devices, never editor text; keep one bounded line.</summary>
    private string Reason(AiProviderCandidate candidate, Exception exception)
    {
        var line = exception is OnnxRuntimeGenAIException ? exception.Message.Split('\n', 2)[0].Trim() : exception.GetType().Name;
        // The native status message continues with the runtime's build path, which is noise for the user.
        if (line.IndexOf(" Status Message:", StringComparison.Ordinal) is > 0 and var status) line = line[..status].Trim();
        if (line.Length > 200) line = line[..200] + "…";
        return L("aiProviderFailure", "Falha do provider {0}: {1}", candidate.Provider, line);
    }

    private void Release() { _prefixSessions.Dispose(); _chatPromptFormatter = null; (_tokenizer as IDisposable)?.Dispose(); _tokenizer = null; _model?.Dispose(); _model = null; }
    public ValueTask DisposeAsync() { Release(); return ValueTask.CompletedTask; }
}
