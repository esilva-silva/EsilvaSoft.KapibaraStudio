using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;
internal sealed class AgentLocalPickerTestPackages : ILocalModelCatalog
{
    public string DefaultDirectory => "models";
    public List<string> Folders { get; } = [AgentLocalPickerTests.Initial, AgentModelProfiles.Nano.InstallFolderName,
        AgentModelProfiles.Lite.InstallFolderName, AgentModelProfiles.StandardFp16.InstallFolderName, "autocomplete"];

    private static LocalModelValidation Package(string folder)
    {
        var model = LocalAgentScript.AgentModel() with { Name = folder, Id = folder, Path = Path.Combine("models", folder) };
        if (folder == "autocomplete") model = model with { Capabilities = LocalModelCapabilities.Autocomplete };
        return new(model, new(LocalModelState.Available, "ok"));
    }
    public Task<IReadOnlyList<LocalModelValidation>> DiscoverAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<LocalModelValidation>>(Folders.Select(Package).ToArray());
    public Task<LocalModelValidation> ValidateAsync(string path, CancellationToken cancellationToken = default) =>
        Task.FromResult(Package(Path.GetFileName(path)));
}
