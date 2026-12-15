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

internal sealed class LegacyChatRecordingModelService(LocalModelDefinition model) : ILocalAiModelService
{
    public string DefaultDirectory => Path.GetDirectoryName(model.Path)!;
    public LocalModelStatus Status { get; } = new(LocalModelState.Available, "fixture");
    public LocalModelDefinition? LoadedModel => model;
    public CapturedRequest? CapturedRequest { get; private set; }
    public event EventHandler? StatusChanged { add { } remove { } }
    public Task<IReadOnlyList<LocalModelValidation>> DiscoverModelsAsync(string? directory = null, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<LocalModelValidation>>([]);
    public Task<LocalModelValidation> ValidateModelAsync(string path, CancellationToken cancellationToken = default) =>
        Task.FromResult(PathEquals(path, model.Path)
            ? new LocalModelValidation(model, new LocalModelStatus(LocalModelState.Available, "fixture"))
            : new LocalModelValidation(null, new LocalModelStatus(LocalModelState.NotInstalled, "fixture")));
    public Task<IReadOnlyList<AiHardwareDevice>> GetAvailableHardwareAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<AiHardwareDevice>>([]);
    public LocalModelCapabilities GetCapabilities() => model.Capabilities;
    public Task<LocalModelDefinition> LoadModelAsync(LocalModelRole role, AutocompleteSettings settings, CancellationToken cancellationToken = default) =>
        Task.FromResult(model);
    public Task UnloadModelAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task SwitchModelAsync(AutocompleteSettings settings, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task<LocalModelGeneration> GenerateAsync(LocalModelRole role, AutocompleteSettings settings,
        Func<LocalModelDefinition, ModelGenerationRequest> request, AiRequestPriority priority,
        AiModelLoadPolicy load = AiModelLoadPolicy.LoadIfNeeded, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("The recorder captures StreamAsync only; inference is never performed.");
    public async IAsyncEnumerable<GeneratedChunk> StreamAsync(LocalModelRole role, AutocompleteSettings settings,
        Func<LocalModelDefinition, ModelGenerationRequest> request, AiRequestPriority priority,
        AiModelLoadPolicy load = AiModelLoadPolicy.LoadIfNeeded,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        CapturedRequest = ToCaptured(request(model));
        await Task.Yield();
        yield return new GeneratedChunk("", 0, true);
    }
    public void CancelGeneration() { }
    public Task<LocalModelTestReport> TestModelAsync(AutocompleteSettings settings, CancellationToken cancellationToken = default) =>
        Task.FromResult(new LocalModelTestReport(false, "recorder fixture; no inference", []));
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private static CapturedRequest ToCaptured(ModelGenerationRequest request) => new(request.Prefix, request.Suffix,
        request.ContextTokens, request.MaximumTokens, request.RequireFullContext, request.Temperature);

    private static bool PathEquals(string left, string right) => string.Equals(Path.GetFullPath(left), Path.GetFullPath(right),
        OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
}
