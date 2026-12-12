using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.Testing;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

/// <summary>
/// Plano Agent DirectML, B5: um modelo residente, descarga ociosa do agente em 5 min (configurável) e descarga sob
/// pressão de memória só sem geração, carga ou pedido na fila. Runtimes e sondas falsos; sem GPU.
/// </summary>
[TestFixture]
public sealed class LocalAgentModelLifecycleTests
{
    private const long GiB = 1024L * 1024 * 1024;
    private static readonly AutocompleteSettings Settings = new() { ModelPath = "agent" };

    private static ModelGenerationRequest Request(LocalModelDefinition _) => new("p", "", 64, 1);

    private static CompletionCatalogFake AgentCatalog() =>
        new() { Validation = new(LocalAgentScript.AgentModel(), new(LocalModelState.Available, "available")) };

    private static async Task WaitForState(LocalAiModelService service, LocalModelState state)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        while (service.Status.State != state) await Task.Delay(1, timeout.Token);
    }

    [Test]
    public async Task AnAgentPackageIsReleasedAfterItsOwnShorterIdleTimeout()
    {
        var clock = new ManualTimeProvider();
        var runtime = new CompletionRuntimeFake();
        await using var service = new LocalAiModelService(AgentCatalog(), () => runtime, timeProvider: clock);
        await service.LoadModelAsync(LocalModelRole.Chat, Settings);
        clock.Advance(TimeSpan.FromMinutes(4));
        Assert.That(runtime.Disposed, Is.False);
        clock.Advance(TimeSpan.FromMinutes(1));
        await WaitForState(service, LocalModelState.NotLoaded);
        Assert.That(runtime.Disposed, Is.True, "Agente: 5 min por padrão, antes dos 10 min do autocomplete.");
    }

    [Test]
    public async Task TheAgentIdleTimeoutIsConfigurable()
    {
        var clock = new ManualTimeProvider();
        var runtime = new CompletionRuntimeFake();
        await using var service = new LocalAiModelService(AgentCatalog(), () => runtime, timeProvider: clock);
        var settings = Settings with { AgentModelIdleTimeoutMinutes = 2 };
        await service.SwitchModelAsync(settings);
        await service.LoadModelAsync(LocalModelRole.Chat, settings);
        clock.Advance(TimeSpan.FromMinutes(2));
        await WaitForState(service, LocalModelState.NotLoaded);
        Assert.Multiple(() =>
        {
            Assert.That(runtime.Disposed, Is.True);
            Assert.That(() => (Settings with { AgentModelIdleTimeoutMinutes = 0 }).Validate(), Throws.ArgumentException);
        });
    }

    [Test]
    public async Task MemoryPressureNeverInterruptsAGenerationAndReleasesTheModelOnceIdle()
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var finish = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var runtime = new CompletionRuntimeFake
        {
            Handler = async (_, token) =>
            {
                entered.TrySetResult();
                await finish.Task.WaitAsync(token);
                return new("ok", 1, TimeSpan.Zero, "dml");
            }
        };
        await using var service = new LocalAiModelService(AgentCatalog(), () => runtime, timeProvider: new ManualTimeProvider());
        var generation = service.GenerateAsync(LocalModelRole.Chat, Settings, Request, AiRequestPriority.Interactive);
        await entered.Task;

        Assert.That(await service.ReleaseUnderMemoryPressureAsync(), Is.False, "Geração ativa: nada é descarregado.");
        Assert.That(runtime.Disposed, Is.False);
        finish.TrySetResult();
        Assert.That((await generation).Result.Text, Is.EqualTo("ok"));

        Assert.That(await service.ReleaseUnderMemoryPressureAsync(), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(runtime.Disposed, Is.True);
            Assert.That(service.LoadedModel, Is.Null);
            Assert.That(service.Status.State, Is.EqualTo(LocalModelState.NotLoaded));
        });
        Assert.That(await service.ReleaseUnderMemoryPressureAsync(), Is.False, "Sem modelo carregado não há o que liberar.");
    }

    [Test]
    public async Task ConcurrentPressureReleasesAndGenerationsDisposeTheRuntimeExactlyOnce()
    {
        var created = new List<CompletionRuntimeFake>();
        await using var service = new LocalAiModelService(AgentCatalog(), () =>
        {
            var runtime = new CompletionRuntimeFake();
            lock (created) created.Add(runtime);
            return runtime;
        }, timeProvider: new ManualTimeProvider());
        var work = Enumerable.Range(0, 40).Select(index => index % 2 == 0
            ? Task.Run(() => service.GenerateAsync(LocalModelRole.Chat, Settings, Request, AiRequestPriority.Interactive))
            : Task.Run(async () => { await service.ReleaseUnderMemoryPressureAsync(); }));
        await Task.WhenAll(work).WaitAsync(TimeSpan.FromSeconds(10));
        await service.UnloadModelAsync();
        lock (created)
            Assert.Multiple(() =>
            {
                Assert.That(created, Is.Not.Empty);
                Assert.That(created.All(runtime => runtime.Disposed), Is.True, "Cada runtime criado é descartado.");
                Assert.That(created.All(runtime => runtime.Disposals == 1), Is.True, "Nenhum runtime é descartado duas vezes.");
            });
    }

    private sealed class Budget(long budget, long usage, bool estimate = false) : IGpuMemoryBudgetProbe
    {
        public int Calls { get; private set; }
        public Task<GpuBudgetResult> QueryAsync(CancellationToken cancellationToken = default)
        {
            Calls++;
            return Task.FromResult(GpuBudgetResult.Of(new("GPU", budget, usage, budget) { IsEstimate = estimate }));
        }
    }

    private sealed class Ram(long? available) : ISystemMemoryProbe
    {
        public long? GetAvailablePhysicalBytes() => available;
    }

    [Test]
    public async Task TheMonitorReleasesAModelOnTheGpuWhenTheProcessExceedsItsBudget()
    {
        var runtime = new CompletionRuntimeFake { RuntimeInfo = new(AiAccelerationMode.Gpu, "dml", "GPU", TimeSpan.Zero) };
        await using var service = new LocalAiModelService(AgentCatalog(), () => runtime, timeProvider: new ManualTimeProvider());
        await service.LoadModelAsync(LocalModelRole.Chat, Settings);
        await using var calm = new LocalModelMemoryPressureMonitor(service, new Budget(8 * GiB, 6 * GiB), new Ram(16 * GiB));
        await using var estimate = new LocalModelMemoryPressureMonitor(service, new Budget(8 * GiB, 9 * GiB, estimate: true), new Ram(16 * GiB));
        await using var pressured = new LocalModelMemoryPressureMonitor(service, new Budget(8 * GiB, 9 * GiB), new Ram(16 * GiB));
        Assert.Multiple(async () =>
        {
            Assert.That(await calm.CheckAsync(), Is.False);
            Assert.That(await estimate.CheckAsync(), Is.False, "Uma estimativa não prova excesso de orçamento.");
            Assert.That(runtime.Disposed, Is.False);
            Assert.That(await pressured.CheckAsync(), Is.True);
            Assert.That(runtime.Disposed, Is.True);
        });
    }

    [Test]
    public async Task LowPhysicalMemoryReleasesAnyLoadedModelAndNothingIsQueriedWithoutOne()
    {
        var runtime = new CompletionRuntimeFake();
        await using var service = new LocalAiModelService(AgentCatalog(), () => runtime, timeProvider: new ManualTimeProvider());
        var gpu = new Budget(8 * GiB, 0);
        await using var monitor = new LocalModelMemoryPressureMonitor(service, gpu, new Ram(256L * 1024 * 1024));
        Assert.That(await monitor.CheckAsync(), Is.False, "Nada carregado: o monitor não consulta nem carrega.");
        Assert.That(gpu.Calls, Is.Zero);
        await service.LoadModelAsync(LocalModelRole.Chat, Settings);
        Assert.That(await monitor.CheckAsync(), Is.True);
        Assert.That(runtime.Disposed, Is.True);
    }
}
