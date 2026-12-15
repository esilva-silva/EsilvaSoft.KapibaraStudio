using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Application;

public interface IAutocompleteService
{
    AutocompleteSettings Settings { get; }
    LocalModelStatus Status { get; }
    event EventHandler? SettingsChanged;
    AutocompleteResult? GetImmediateCompletion(AutocompleteRequest request) => null;
    Task ConfigureAsync(AutocompleteSettings settings, CancellationToken cancellationToken = default);
    Task<AutocompleteResult?> GetCompletionAsync(AutocompleteRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Pedido restrito às origens que a política do chamador permite. A implementação padrão só encaminha quando a
    /// política é <see cref="CompletionSourcePolicy.All"/>; com qualquer restrição ela se abstém, porque uma
    /// implementação que não sabe separar dicionário de IA não pode prometer que respeitou a restrição.
    /// </summary>
    Task<AutocompleteResult?> GetCompletionAsync(AutocompleteRequest request, CompletionSourcePolicy policy,
        CancellationToken cancellationToken = default) =>
        policy == CompletionSourcePolicy.All ? GetCompletionAsync(request, cancellationToken) : Task.FromResult<AutocompleteResult?>(null);

    Task<LocalModelStatus> TestModelAsync(CancellationToken cancellationToken = default);

    /// <summary>Complete model check with steps and metrics; the default adapts <see cref="TestModelAsync"/>.</summary>
    async Task<LocalModelTestReport> RunModelTestAsync(CancellationToken cancellationToken = default)
    {
        var status = await TestModelAsync(cancellationToken).ConfigureAwait(false);
        return new(status.State == LocalModelState.Ready, status.Message, []);
    }
}
