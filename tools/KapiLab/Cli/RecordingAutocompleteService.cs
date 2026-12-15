using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.KapiLab.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Cli;

internal sealed class RecordingAutocompleteService(AutocompleteSettings settings) : IAutocompleteService
{
    public AutocompleteSettings Settings { get; } = settings;
    public LocalModelStatus Status { get; } = new(LocalModelState.Available, "fixture");
    public event EventHandler? SettingsChanged { add { } remove { } }
    public Task ConfigureAsync(AutocompleteSettings value, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task<AutocompleteResult?> GetCompletionAsync(AutocompleteRequest request, CancellationToken cancellationToken = default) =>
        Task.FromResult<AutocompleteResult?>(null);
    public Task<LocalModelStatus> TestModelAsync(CancellationToken cancellationToken = default) => Task.FromResult(Status);
}
