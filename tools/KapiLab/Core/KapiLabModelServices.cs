using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

/// <summary>Creates the KapiLab model service with a user-profile-wide GPU model-load lease.</summary>
internal static class KapiLabModelServices
{
    public static LocalAiModelService Create(LocalModelCatalog catalog, KapiLabModelFileAccess fileAccess, string command,
        string workspace, GpuExecutionMode gpuMode, IAutocompleteDiagnostics? diagnostics = null, bool allowUnvalidatedPrefixCache = false)
    {
        var hardware = new OnnxHardwareProbe();
        var runId = Guid.NewGuid().ToString("N");
        return new LocalAiModelService(catalog, () => new GpuLeaseModelRuntime(
            new OnnxLocalModelRuntime(diagnostics: diagnostics, fileAccess: fileAccess, hardware: hardware,
                allowUnvalidatedPrefixCache: allowUnvalidatedPrefixCache), hardware,
            GpuModelLoadLock.DefaultLockDirectory, command, runId, workspace, gpuMode), hardware, diagnostics);
    }

    public static bool IsGpuLockUnavailable(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
            if (current is GpuModelLoadLockUnavailableException or GpuCoordinationException) return true;
        return false;
    }
}
