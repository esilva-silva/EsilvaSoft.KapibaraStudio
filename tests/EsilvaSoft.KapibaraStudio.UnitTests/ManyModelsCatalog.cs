using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.Testing;
using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class ManyModelsCatalog(params LocalModelDefinition[] models) : ILocalModelCatalog
{
    public string DefaultDirectory => "models";
    public Task<IReadOnlyList<LocalModelValidation>> DiscoverAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<LocalModelValidation>>(
            [.. models.Select(model => new LocalModelValidation(model, new(LocalModelState.Available, "available")))]);
    public Task<LocalModelValidation> ValidateAsync(string path, CancellationToken cancellationToken = default) =>
        Task.FromResult(new LocalModelValidation(models.FirstOrDefault(model => model.Path == path),
            new(LocalModelState.Available, "available")));
}
