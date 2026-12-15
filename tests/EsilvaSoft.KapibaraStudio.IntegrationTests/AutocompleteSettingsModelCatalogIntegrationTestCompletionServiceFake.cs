using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using static EsilvaSoft.KapibaraStudio.IntegrationTests.LocalModelDiskFixture;
using EsilvaSoft.KapibaraStudio.UnitTests;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

internal sealed class AutocompleteSettingsModelCatalogIntegrationTestCompletionServiceFake : IAutocompleteService
{
    public AutocompleteSettings Settings { get; private set; } = new();
    public LocalModelStatus Status { get; } = new(LocalModelState.Ready, "Pronto · cpu");
    public event EventHandler? SettingsChanged;

    public Task ConfigureAsync(AutocompleteSettings settings, CancellationToken cancellationToken = default)
    {
        Settings = settings;
        SettingsChanged?.Invoke(this, EventArgs.Empty);
        return Task.CompletedTask;
    }

    public Task<AutocompleteResult?> GetCompletionAsync(AutocompleteRequest request, CancellationToken cancellationToken = default) => Task.FromResult<AutocompleteResult?>(null);
    public Task<LocalModelStatus> TestModelAsync(CancellationToken cancellationToken = default) => Task.FromResult(Status);
}
