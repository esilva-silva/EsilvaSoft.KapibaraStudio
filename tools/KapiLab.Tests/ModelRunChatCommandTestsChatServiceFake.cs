using System.Runtime.CompilerServices;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Tests;

internal sealed class ModelRunChatCommandTestsChatServiceFake : ILocalAiModelService
{
    internal static readonly LocalModelDefinition Definition = new("qwen3-test", "Qwen3", "package", "Qwen3")
    {
        PromptFormat = LocalModelPromptFormats.Qwen3ChatMlTools,
        Capabilities = LocalModelCapabilities.Chat,
        ContextLength = 4096,
    };

    public IReadOnlyList<string> Chunks { get; init; } = ["texto"];
    public bool Complete { get; init; } = true;
    public TimeSpan? FirstToken { get; init; }
    public LocalModelUnavailableReason? UnavailableReason { get; init; }
    public ModelGenerationRequest? Request { get; private set; }
    public LocalModelRole? Role { get; private set; }
    public AiRequestPriority? Priority { get; private set; }
    public string DefaultDirectory => "package";
    public LocalModelStatus Status => new(LocalModelState.Ready, "pronto");
    public LocalModelDefinition? LoadedModel => Definition;
    public event EventHandler? StatusChanged { add { } remove { } }
    public Task<IReadOnlyList<LocalModelValidation>> DiscoverModelsAsync(string? directory = null, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<LocalModelValidation>>([]);
    public Task<LocalModelValidation> ValidateModelAsync(string path, CancellationToken cancellationToken = default)
        => Task.FromResult(new LocalModelValidation(Definition, Status));
    public Task<IReadOnlyList<AiHardwareDevice>> GetAvailableHardwareAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<AiHardwareDevice>>([]);
    public LocalModelCapabilities GetCapabilities() => Definition.Capabilities;
    public Task<LocalModelDefinition> LoadModelAsync(LocalModelRole role, AutocompleteSettings settings, CancellationToken cancellationToken = default)
        => Task.FromResult(Definition);
    public Task UnloadModelAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task SwitchModelAsync(AutocompleteSettings settings, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task<LocalModelGeneration> GenerateAsync(LocalModelRole role, AutocompleteSettings settings,
        Func<LocalModelDefinition, ModelGenerationRequest> request, AiRequestPriority priority,
        AiModelLoadPolicy load = AiModelLoadPolicy.LoadIfNeeded, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();
    public async IAsyncEnumerable<GeneratedChunk> StreamAsync(LocalModelRole role, AutocompleteSettings settings,
        Func<LocalModelDefinition, ModelGenerationRequest> request, AiRequestPriority priority,
        AiModelLoadPolicy load = AiModelLoadPolicy.LoadIfNeeded, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        Role = role;
        Priority = priority;
        Request = request(Definition);
        if (UnavailableReason is { } reason)
            throw new LocalModelUnavailableException("recusa tipada") { UnavailableReason = reason };
        var count = 0;
        foreach (var text in Chunks)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await Task.Yield();
            yield return new GeneratedChunk(text, ++count, false) { TokenId = count };
        }
        yield return new GeneratedChunk("", count, true)
        {
            Provider = "cpu", Elapsed = TimeSpan.FromMilliseconds(4), TimeToFirstToken = FirstToken,
            IsComplete = Complete,
        };
    }
    public void CancelGeneration() { }
    public Task<LocalModelTestReport> TestModelAsync(AutocompleteSettings settings, CancellationToken cancellationToken = default)
        => Task.FromResult(new LocalModelTestReport(true, "ok", []));
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
