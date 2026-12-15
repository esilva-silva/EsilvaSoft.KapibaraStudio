using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;



namespace EsilvaSoft.KapibaraStudio.Testing;


internal sealed class CompletionServiceFake : IAutocompleteService
{
    public AutocompleteSettings Settings { get; private set; } = new() { DelayMilliseconds = 50 };
    // Ajustável: a política LoadedOnly da sugestão automática decide pelo estado do modelo, e o teste precisa poder
    // representar "modelo ausente" sem trocar de duplo.
    public LocalModelStatus Status { get; set; } = new(LocalModelState.Ready, "Pronto · cpu");
    public event EventHandler? SettingsChanged;
    public Func<AutocompleteRequest, Task<AutocompleteResult?>> Handler { get; set; } = _ => Task.FromResult<AutocompleteResult?>(new("find({})\n.limit(100)", true, "IA local"));
    public Task ConfigureAsync(AutocompleteSettings settings, CancellationToken cancellationToken = default) { Settings = settings; SettingsChanged?.Invoke(this, EventArgs.Empty); return Task.CompletedTask; }
    public Task<AutocompleteResult?> GetCompletionAsync(AutocompleteRequest request, CancellationToken cancellationToken = default) => Handler(request);

    /// <summary>
    /// Representa o serviço real, não só o transporte: a origem de IA só responde quando a política a permite, e com
    /// <see cref="CompletionSourcePolicy.MayLoadModel"/> falso (LoadedOnly) ela exige o modelo já pronto — sem isso o
    /// duplo geraria onde o produto se abstém. Por padrão este duplo não tem dicionário lexical, então só a IA
    /// responde; com <see cref="AnswersAsDictionary"/> o <see cref="Handler"/> faz o papel do dicionário lexical, a
    /// única origem não determinística-contextual que o ghost ainda consulta.
    /// </summary>
    public Task<AutocompleteResult?> GetCompletionAsync(AutocompleteRequest request, CompletionSourcePolicy policy,
        CancellationToken cancellationToken = default)
    {
        LastPolicy = policy;
        if (AnswersAsDictionary && policy.Dictionary) return Handler(request);
        return policy.Ai && (policy.MayLoadModel || Status.State == LocalModelState.Ready)
            ? Handler(request)
            : Task.FromResult<AutocompleteResult?>(null);
    }

    /// <summary>O <see cref="Handler"/> responde pela origem dicionário (fallback do ghost) em vez da IA.</summary>
    public bool AnswersAsDictionary { get; set; }

    /// <summary>Política do último pedido recebido; o teste confere que o caminho automático pede sob LoadedOnly.</summary>
    public CompletionSourcePolicy? LastPolicy { get; private set; }
    public Task<LocalModelStatus> TestModelAsync(CancellationToken cancellationToken = default) => Task.FromResult(Status);
}
