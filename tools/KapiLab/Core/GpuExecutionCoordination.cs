using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;


internal static class GpuExecutionCoordination
{
    public static bool TryParseMode(bool viaQueue, bool standaloneGpu, out GpuExecutionMode mode)
    {
        mode = (viaQueue, standaloneGpu) switch
        {
            (false, false) => GpuExecutionMode.Unspecified,
            (true, false) => GpuExecutionMode.ViaQueue,
            (false, true) => GpuExecutionMode.Standalone,
            _ => GpuExecutionMode.Unspecified,
        };
        return !(viaQueue && standaloneGpu);
    }

    public static bool HasQueueToken() => !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("KAPILAB_GPU_TOKEN"));

    public static async Task WaitForStandaloneResumeAsync(string workspace, TimeSpan pollInterval, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(pollInterval, TimeSpan.Zero);
        var root = Path.GetFullPath(workspace);
        var temporaryDirectory = Directory.CreateDirectory(Path.Combine(root, "tmp")).FullName;
        LabWorkspace.RefuseBlindInput(temporaryDirectory, root);
        var pausePath = Path.Combine(temporaryDirectory, "gpu.pause");
        LabWorkspace.RefuseBlindInput(pausePath, root);
        while (File.Exists(pausePath) || Directory.Exists(pausePath))
        {
            await Task.Delay(pollInterval, cancellationToken).ConfigureAwait(false);
            LabWorkspace.RefuseBlindInput(pausePath, root);
        }
        cancellationToken.ThrowIfCancellationRequested();
    }
}
