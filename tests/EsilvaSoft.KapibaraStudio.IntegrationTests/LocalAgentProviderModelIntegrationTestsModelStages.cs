using EsilvaSoft.KapibaraStudio.SystemAdapters;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.Testing;
using EsilvaSoft.KapibaraStudio.UnitTests;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

internal sealed class LocalAgentProviderModelIntegrationTestsModelStages : IAutocompleteDiagnostics
{
    private readonly System.Diagnostics.Stopwatch _elapsed = System.Diagnostics.Stopwatch.StartNew();

    public void Record(string eventName, string? detail = null, TimeSpan? duration = null)
    {
        // Only report stage names. Details can contain local paths or model input.
        TestContext.Progress.WriteLine($"{_elapsed.Elapsed.TotalSeconds:F2}s {eventName}");
    }
}
