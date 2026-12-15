using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

internal sealed class RemoteModelCatalogProjection
{
    private RemoteModelVariant[] _availableVariants = [];
    internal IReadOnlyList<RemoteModelVariant> AvailableVariants => _availableVariants;
    internal RemoteModelOption[] Project(
        IEnumerable<RemoteModelVariant> variants,
        string directory,
        bool gpuMissing,
        Func<bool> showLegacyModels,
        IEnumerable<LocalModelOption> models,
        IEnumerable<LocalModelOption> agentModels,
        StringComparison pathComparison,
        Func<string, RemoteModelVariant, bool> isInstalled)
    {
        _availableVariants = variants.ToArray();
        return _availableVariants.Where(variant => showLegacyModels() || variant.Identity?.Legacy != true || isInstalled(directory, variant))
            .OrderBy(variant => variant.Identity?.Legacy == true).Select(variant =>
        {
            var previous = models.Concat(agentModels).OrderByDescending(item => item.Model?.Metadata?.Version == variant.ReleaseVersion)
                .ThenByDescending(item => string.Equals(item.Reference, variant.FolderName, pathComparison))
                .FirstOrDefault(item => !item.IsExternal &&
                (string.Equals(item.Reference, variant.FolderName, pathComparison) ||
                 variant.Identity is { } model && item.Identity == model &&
                 (item.Reference.EndsWith("-ONNX-" + variant.Variant, pathComparison) ||
                  item.Reference.EndsWith("-ONNX-" + variant.Variant + "-v" + variant.ReleaseVersion, pathComparison))));
            var version = previous?.Model?.Metadata?.Version;
            if (previous is not null && version is not null && version == variant.ReleaseVersion)
                variant = variant with { FolderName = previous.Reference };
            if (variant.ReleaseVersion is { } available && KapiCatalog.IsUpdate(version, available)
                && previous is not null && string.Equals(previous.Reference, variant.FolderName, pathComparison))
                variant = variant with { FolderName = variant.FolderName + "-v" + available };
            return new RemoteModelOption(variant, isInstalled(directory, variant),
                gpuMissing && variant.Flavor?.Hardware == AiAccelerationMode.Gpu, version);
        }).ToArray();
    }
}
