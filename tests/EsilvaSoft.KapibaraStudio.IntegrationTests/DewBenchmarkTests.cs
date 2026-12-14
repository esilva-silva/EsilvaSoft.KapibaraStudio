using System.Diagnostics;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.SystemAdapters;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

[TestFixture, NonParallelizable, Category("LocalModelIntegration")]
public sealed class DewBenchmarkTests
{
    [Test, Explicit("Medição manual com o pacote local KAPI_AGENT_MODEL")]
    public async Task MeasureDew()
    {
        var path = Environment.GetEnvironmentVariable("KAPI_AGENT_MODEL");
        if (string.IsNullOrEmpty(path)) Assert.Ignore("Informe KAPI_AGENT_MODEL.");
        var files = new LocalModelFileAccess();
        var catalog = new LocalModelCatalog(fileAccess: files, workspacePaths: new LocalWorkspacePathResolver());
        var model = (await catalog.ValidateAsync(path!)).Model!;
        Assert.That(model.Metadata?.IsDew12, Is.True);
        var reported = OnnxHardwareProbe.EnumerateDevices();
        var probe = new DxgiGpuMemoryBudgetProbe(devices: () => reported);
        var devices = probe.Enumerate();
        foreach (var device in devices) TestContext.Progress.WriteLine($"{device.DeviceKey} {device.Description}");
        var key = Environment.GetEnvironmentVariable("KAPI_DEW_DEVICE") ?? "cpu";
        var adapter = devices.SingleOrDefault(g => g.DeviceKey == key);
        var turns = int.TryParse(Environment.GetEnvironmentVariable("KAPI_DEW_TURNS"), out var n) ? n : 3;
        var context = int.TryParse(Environment.GetEnvironmentVariable("KAPI_DEW_CONTEXT"), out var size) ? size : 4096;
        var threads = int.TryParse(Environment.GetEnvironmentVariable("KAPI_DEW_THREADS"), out var count) ? count : 0;
        var route = new DewExecution(key, adapter?.Description ?? "CPU", context)
        {
            CpuThreads = threads, CaptureGraph = Environment.GetEnvironmentVariable("KAPI_DEW_CAPTURE") == "1",
            ShareBuffer = Environment.GetEnvironmentVariable("KAPI_DEW_SHARE") != "0"
        };
        Assert.That(route.IsCpu || adapter is not null, Is.True);
        using var process = Process.GetCurrentProcess();
        long ram = 0, local = 0, shared = 0;
        using var stop = new CancellationTokenSource();
        var sampler = Task.Run(async () =>
        {
            using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(50));
            while (!stop.IsCancellationRequested && await timer.WaitForNextTickAsync())
            {
                process.Refresh();
                ram = Math.Max(ram, process.PrivateMemorySize64);
                if (adapter is null) continue;
                var gpu = probe.Enumerate().Single(g => g.DeviceKey == key);
                local = Math.Max(local, gpu.CurrentUsageBytes ?? 0);
                shared = Math.Max(shared, gpu.NonLocalUsageBytes);
            }
        });
        try
        {
            await using var runtime = new OnnxLocalModelRuntime(new LocalAgentProviderModelIntegrationTests.ModelStages(), fileAccess: files);
            await runtime.InitializeAsync(model, new AutocompleteSettings { DewRoute = route });
            var info = runtime.RuntimeInfo!;
            TestContext.Progress.WriteLine($"Dew {route} load_ms={info.LoadTime.TotalMilliseconds:F0}");
            Assert.That(info.Backend, Is.EqualTo(route.IsCpu ? AiAccelerationMode.Cpu : AiAccelerationMode.Gpu));
            var prompt = new ModelChatPrompt([new("user", "Explique em uma frase curta o que é um índice no MongoDB.")], DisableReasoning: true);
            for (var turn = 1; turn <= turns; turn++)
            {
                var result = await runtime.GenerateAsync(new("", "", context, 48) { ChatPrompt = prompt, MaxLength = context });
                Assert.That(result.Text, Is.Not.Empty);
                using var snapshot = Process.GetCurrentProcess();
                TestContext.Progress.WriteLine($"turn={turn} ttft_ms={result.TimeToFirstToken?.TotalMilliseconds:F0} elapsed_ms={result.Elapsed.TotalMilliseconds:F0} tok_s={result.GeneratedTokens / result.Elapsed.TotalSeconds:F2} private_MiB={snapshot.PrivateMemorySize64 >> 20}");
            }
            if (!route.IsCpu) Assert.That(local + shared, Is.GreaterThan(128L << 20), "Sem alocação de pesos no adaptador selecionado.");
        }
        finally
        {
            await stop.CancelAsync();
            await sampler;
            TestContext.Progress.WriteLine($"peak_MiB private={ram >> 20} local={local >> 20} nonlocal={shared >> 20}");
        }
    }
}
