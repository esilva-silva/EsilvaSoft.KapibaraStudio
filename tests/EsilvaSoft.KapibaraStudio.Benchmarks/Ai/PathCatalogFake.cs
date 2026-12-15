using EsilvaSoft.KapibaraStudio.Infrastructure;
using System.Runtime.CompilerServices;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.SystemAdapters;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.Benchmarks.Ai;

/// <summary>Catálogo que aceita qualquer pasta; o harness não valida pacote, ele mede.</summary>
internal sealed class PathCatalogFake : ILocalModelCatalog
{
    public string DefaultDirectory => "models";

    public Task<IReadOnlyList<LocalModelValidation>> DiscoverAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<LocalModelValidation>>([]);

    public Task<LocalModelValidation> ValidateAsync(string path, CancellationToken cancellationToken = default) =>
        Task.FromResult(new LocalModelValidation(new("fake", "Pacote falso", path, "Qwen2.5-Coder"),
            new(LocalModelState.Available, "disponível")));
}
