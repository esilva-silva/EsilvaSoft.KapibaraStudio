using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.Testing;
using static EsilvaSoft.KapibaraStudio.Testing.LocalAgentScript;
using ScriptedRuntime = EsilvaSoft.KapibaraStudio.Testing.ScriptedAgentRuntime;
using Step = EsilvaSoft.KapibaraStudio.Testing.ScriptedAgentStep;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class FolderCatalog(params AgentModelProfile[] installed) : ILocalModelCatalog
{
    public string DefaultDirectory => "models";
    public List<string> Validated { get; } = [];
    /// <summary>Packages in other folders that declare a profile in their metadata <c>profile</c> block.</summary>
    public Dictionary<string, LocalModelAgentProfileMetadata> Declared { get; } = new(StringComparer.OrdinalIgnoreCase);

    private LocalModelDefinition? Package(string folder)
    {
        var profile = installed.FirstOrDefault(item => string.Equals(item.InstallFolderName, folder, StringComparison.OrdinalIgnoreCase));
        var declared = Declared.GetValueOrDefault(folder);
        if (profile is null && declared is null && folder != "custom-agent") return null;
        var model = AgentModel(maxToolCalls: 10, maxResultBytes: 8192) with { Id = folder, Name = folder, Path = Path.Combine("models", folder) };
        if (declared?.Variant == "dml-int4-kq")
            return model with { Metadata = model.Metadata! with { AgentProfile = declared, ModelId = "kapi.dew.mongo", Version = "1.2.0", Architecture = "qwen3" } };
        return model with { Metadata = model.Metadata! with { AgentProfile = declared } };
    }

    public Task<IReadOnlyList<LocalModelValidation>> DiscoverAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<LocalModelValidation>>(installed.Select(profile => profile.InstallFolderName).Concat(Declared.Keys)
            .Select(folder => new LocalModelValidation(Package(folder), new(LocalModelState.Available, "available"))).ToArray());

    public Task<LocalModelValidation> ValidateAsync(string path, CancellationToken cancellationToken = default)
    {
        var folder = Path.GetFileName(path);
        lock (Validated) Validated.Add(folder);
        return Task.FromResult(Package(folder) is { } model
            ? new LocalModelValidation(model, new(LocalModelState.Available, "available"))
            : new LocalModelValidation(null, new(LocalModelState.MissingFiles, "missing")));
    }
}
