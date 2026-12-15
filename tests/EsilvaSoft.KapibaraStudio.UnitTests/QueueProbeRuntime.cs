using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.Desktop;
using Microsoft.Extensions.DependencyInjection;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

/// <summary>
/// Runtime falso que observa a fila: conta quantas gerações estão dentro dele ao mesmo tempo — com um
/// <c>Task.Yield</c> no meio, para que uma sobreposição de verdade fosse observável — e mantém um relógio
/// simulado que avança <see cref="ServiceTime"/> por geração. Nenhuma espera real acontece: o tempo de fila
/// reportado é o da aritmética da serialização, não o do escalonador do sistema operacional.
/// </summary>
internal sealed class QueueProbeRuntime : ILocalModelRuntime
{
    /// <summary>Custo simulado de uma geração.</summary>
    public static readonly TimeSpan ServiceTime = TimeSpan.FromMilliseconds(40);

    private readonly object _gate = new();
    private readonly List<double> _starts = [];
    private int _inside;
    private double _now;

    public int Initializations { get; private set; }
    public int Generations { get; private set; }
    public int MaximumConcurrency { get; private set; }

    /// <summary>Instante simulado de início de cada geração, na ordem em que foram atendidas.</summary>
    public IReadOnlyList<double> SimulatedStarts { get { lock (_gate) return [.. _starts]; } }

    public Task InitializeAsync(LocalModelDefinition model, AutocompleteSettings settings, CancellationToken cancellationToken = default)
    {
        lock (_gate) Initializations++;
        return Task.CompletedTask;
    }

    public async Task<ModelGenerationResult> GenerateAsync(ModelGenerationRequest request, CancellationToken cancellationToken = default)
    {
        double started;
        lock (_gate)
        {
            Generations++;
            _inside++;
            MaximumConcurrency = Math.Max(MaximumConcurrency, _inside);
            started = _now;
            _starts.Add(started);
            _now += ServiceTime.TotalMilliseconds;
        }
        // Janela real de sobreposição: se a fila deixasse duas gerações entrarem, o contador acima as veria.
        await Task.Yield();
        lock (_gate) _inside--;
        return new("collection.find({})", 6, ServiceTime, "cpu") { TimeToFirstToken = TimeSpan.FromMilliseconds(5) };
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
