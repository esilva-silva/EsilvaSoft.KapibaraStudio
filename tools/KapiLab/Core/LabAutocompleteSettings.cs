using System.Diagnostics;
using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.KapiLab.Cli;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

/// <summary>Configuração do laboratório para o provider local: só expõe as settings; não gera autocomplete.</summary>
internal sealed class LabAutocompleteSettings(AutocompleteSettings settings) : IAutocompleteService
{
    public AutocompleteSettings Settings { get; } = settings;
    public LocalModelStatus Status => new(LocalModelState.Ready, "");
    public event EventHandler? SettingsChanged { add { } remove { } }
    public Task ConfigureAsync(AutocompleteSettings settings, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("Settings fixas no laboratório.");
    public Task<AutocompleteResult?> GetCompletionAsync(AutocompleteRequest request, CancellationToken cancellationToken = default) =>
        Task.FromResult<AutocompleteResult?>(null);
    public Task<LocalModelStatus> TestModelAsync(CancellationToken cancellationToken = default) => Task.FromResult(Status);
}
