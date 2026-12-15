using System.Diagnostics;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.Application;

/// <summary>Owns the pending runtime until the service has completed loading and can take ownership.</summary>
internal sealed class LocalAiRuntimeLoad(Func<ILocalModelRuntime> runtimeFactory)
{
    private ILocalModelRuntime? _runtime;
    private Stopwatch? _watch;

    internal TimeSpan Elapsed => _watch?.Elapsed ?? TimeSpan.Zero;

    internal ILocalModelRuntime CreateRuntime() => _runtime = runtimeFactory();

    internal async Task<ActiveModel> InitializeAsync(LocalModelDefinition model, AutocompleteSettings settings,
        IProgress<string> progress, CancellationToken token)
    {
        var runtime = _runtime ?? throw new InvalidOperationException("The pending runtime has not been created.");
        _watch = Stopwatch.StartNew();
        await runtime.InitializeAsync(model, settings, progress, token).ConfigureAwait(false);
        token.ThrowIfCancellationRequested();
        return new ActiveModel(model, runtime, runtime.RuntimeInfo);
    }

    internal void TransferOwnership() => _runtime = null;

    internal async Task DiscardAsync()
    {
        if (_runtime is not { } runtime) return;
        _runtime = null;
        try { await runtime.DisposeAsync().ConfigureAwait(false); }
        catch (Exception) { /* The original failure is the one reported. */ }
    }
}
