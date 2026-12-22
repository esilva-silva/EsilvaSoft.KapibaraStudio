using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

/// <summary>Settings of the evaluation; the format preference changes per case, like the user's choice in the Studio.</summary>
internal sealed class ToolFormatEvalSettings(AutocompleteSettings settings) : IAutocompleteService
{
    public AutocompleteSettings Base { get; } = settings;
    public AutocompleteSettings Settings { get; set; } = settings;
    public LocalModelStatus Status => new(LocalModelState.Ready, "");
    public event EventHandler? SettingsChanged { add { } remove { } }
    public Task ConfigureAsync(AutocompleteSettings settings, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("Settings fixas no laboratório.");
    public Task<AutocompleteResult?> GetCompletionAsync(AutocompleteRequest request, CancellationToken cancellationToken = default) =>
        Task.FromResult<AutocompleteResult?>(null);
    public Task<LocalModelStatus> TestModelAsync(CancellationToken cancellationToken = default) => Task.FromResult(Status);
}
