using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;



namespace EsilvaSoft.KapibaraStudio.Testing;


internal sealed class CompletionCatalogFake : ILocalModelCatalog
{
    public string DefaultDirectory => "models";
    public LocalModelValidation Validation { get; set; } = new(new("qwen-test", "Qwen Coder", "models", "Qwen2.5-Coder"), new(LocalModelState.Available, "available"));
    public Task<IReadOnlyList<LocalModelValidation>> DiscoverAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<LocalModelValidation>>([Validation]);
    public Task<LocalModelValidation> ValidateAsync(string path, CancellationToken cancellationToken = default) => Task.FromResult(Validation);
}
