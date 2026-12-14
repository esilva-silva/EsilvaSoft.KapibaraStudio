using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

/// <summary>
/// Plano Agent DirectML, B2: orçamento de VRAM do adaptador do DirectML com DXGI falso. O casamento entre o EP device
/// do WinML e o adaptador DXGI é por LUID (ou número do adaptador DXGI), nunca pela posição nas listas.
/// </summary>
[TestFixture]
public sealed class DxgiGpuMemoryBudgetProbeTests
{
    private const long GiB = 1024L * 1024 * 1024;
    private const ulong IntegratedLuid = 0x0000_0000_0001_A2B3;
    private const ulong DiscreteLuid = 0x0000_0001_0000_C4D5;

    private sealed class FakeDxgi(params DxgiAdapterInfo[] adapters) : IDxgiAdapterSource
    {
        public Exception? Failure { get; init; }
        public int Calls { get; private set; }
        public IReadOnlyList<DxgiAdapterInfo> EnumerateAdapters()
        {
            Calls++;
            if (Failure is not null) throw Failure;
            return adapters;
        }
    }

    private static OnnxEpDevice Dml(long memory, int? number, ulong? luid, string name = "GPU") =>
        new(DxgiGpuMemoryBudgetProbe.DirectMlProvider, AiAccelerationMode.Gpu, name, memory, number) { Luid = luid };

    private static DxgiGpuMemoryBudgetProbe Probe(FakeDxgi dxgi, params OnnxEpDevice[] devices) =>
        new(dxgi, () => devices, () => true);

    [Test]
    public async Task DewBindsTheChosenAdapterEvenWhenTheIntegratedGpuComesFirst()
    {
        var iris = new DxgiAdapterInfo(0, IntegratedLuid, "Intel Iris Xe", GiB / 8)
            { VendorId = 0x8086, DeviceId = 1, BudgetBytes = 8 * GiB, CurrentUsageBytes = GiB };
        var mx = new DxgiAdapterInfo(1, DiscreteLuid, "MX550", 2 * GiB)
            { VendorId = 0x10de, DeviceId = 2, BudgetBytes = 2 * GiB, CurrentUsageBytes = 0 };
        var devices = await Probe(new FakeDxgi(iris, mx), Dml(GiB / 8, 0, IntegratedLuid), Dml(2 * GiB, 1, DiscreteLuid)).QueryAllAsync();
        Assert.That(devices, Has.Count.EqualTo(2));
        Assert.That(devices.Single(g => g.IsIntegrated).AvailableBytes, Is.EqualTo(7 * GiB));
        var settings = new AutocompleteSettings { DewRoute = new(iris.DeviceKey, iris.Description, 2048) };
        var model = new LocalModelDefinition("dew", "Dew", "dew", "qwen3")
        {
            Metadata = new()
            {
                ModelId = "kapi.dew.mongo", Architecture = "qwen3", Version = "1.2.0", Hardware = [AiAccelerationMode.Gpu],
                AgentProfile = new() { Id = "nano", MaxLength = 4096, Variant = "dml-int4-kq", ExecutionProvider = "dml" }
            }
        };
        var hardware = devices.Select(g => new AiHardwareDevice(AiAccelerationMode.Gpu, "DirectML", g.AdapterName, true)
            { DeviceKey = g.DeviceKey }).ToArray();
        var plan = AiProviderSelector.Plan(settings, hardware, model);
        Assert.That(plan.Candidates.Single().Device, Is.EqualTo("Intel Iris Xe"));
        Assert.That(plan.AllowFallback, Is.False);
        Assert.Throws<EsilvaSoft.KapibaraStudio.Application.AiProviderUnavailableException>(() =>
            AiProviderSelector.Plan(settings, [hardware[0]], model));
    }

    [Test]
    public void TheDirectMlDeviceIsMatchedByLuidEvenWhenDxgiEnumeratesTheIntegratedGpuFirst()
    {
        var dxgi = new FakeDxgi(
            new DxgiAdapterInfo(0, IntegratedLuid, "Integrada", 512L * 1024 * 1024) { BudgetBytes = 3 * GiB, CurrentUsageBytes = GiB / 2 },
            new DxgiAdapterInfo(1, DiscreteLuid, "Discreta", 16 * GiB) { BudgetBytes = 15 * GiB, CurrentUsageBytes = 2 * GiB });
        // WinML lists the integrated device first; DirectML runs on the one with the most dedicated memory.
        var result = Probe(dxgi, Dml(512L * 1024 * 1024, 0, IntegratedLuid, "Integrada"), Dml(16 * GiB, 1, DiscreteLuid, "Discreta")).Query();
        Assert.Multiple(() =>
        {
            Assert.That(result.Reason, Is.EqualTo(GpuBudgetUnavailableReason.None));
            Assert.That(result.Budget!.AdapterName, Is.EqualTo("Discreta"));
            Assert.That(result.Budget.BudgetBytes, Is.EqualTo(15 * GiB));
            Assert.That(result.Budget.AvailableBytes, Is.EqualTo(13 * GiB));
            Assert.That(result.Budget.IsEstimate, Is.False);
        });
    }

    [Test]
    public void ALuidMismatchIsNeverResolvedByPosition()
    {
        var dxgi = new FakeDxgi(new DxgiAdapterInfo(1, IntegratedLuid, "Outra", 16 * GiB) { BudgetBytes = 15 * GiB, CurrentUsageBytes = 0 });
        var result = Probe(dxgi, Dml(16 * GiB, 1, DiscreteLuid)).Query();
        Assert.That(result.Reason, Is.EqualTo(GpuBudgetUnavailableReason.AdapterNotMatched),
            "Mesmo número de adaptador, LUID diferente: o LUID decide.");
    }

    [Test]
    public void WithoutALuidTheDxgiAdapterNumberDecidesAndSoftwareAdaptersNeverMatch()
    {
        var dxgi = new FakeDxgi(
            new DxgiAdapterInfo(0, 7, "Microsoft Basic Render Driver", 0, IsSoftware: true) { BudgetBytes = 8 * GiB, CurrentUsageBytes = 0 },
            new DxgiAdapterInfo(2, 9, "Discreta", 6 * GiB) { BudgetBytes = 5 * GiB, CurrentUsageBytes = GiB });
        Assert.Multiple(() =>
        {
            Assert.That(Probe(dxgi, Dml(6 * GiB, 2, null)).Query().Budget!.AvailableBytes, Is.EqualTo(4 * GiB));
            Assert.That(Probe(dxgi, Dml(6 * GiB, 0, null)).Query().Reason, Is.EqualTo(GpuBudgetUnavailableReason.AdapterNotMatched));
            Assert.That(Probe(dxgi, Dml(6 * GiB, null, null)).Query().Reason, Is.EqualTo(GpuBudgetUnavailableReason.AdapterNotMatched));
        });
    }

    [Test]
    public void AnAdapterWithoutLiveBudgetFallsBackToItsDedicatedMemoryAsAnEstimate()
    {
        var dxgi = new FakeDxgi(new DxgiAdapterInfo(0, DiscreteLuid, "Sem IDXGIAdapter3", 2 * GiB));
        var result = Probe(dxgi, Dml(2 * GiB, 0, DiscreteLuid)).Query();
        Assert.Multiple(() =>
        {
            Assert.That(result.Budget!.IsEstimate, Is.True);
            Assert.That(result.Budget.AvailableBytes, Is.EqualTo(2 * GiB));
        });
    }

    [Test]
    public void ADxgiFailureUsesTheReportedDeviceMemoryOrReportsTheFailure()
    {
        var broken = new FakeDxgi { Failure = new InvalidOperationException("sem DXGI") };
        Assert.Multiple(() =>
        {
            var estimate = Probe(broken, Dml(6 * GiB, 0, DiscreteLuid)).Query();
            Assert.That(estimate.Budget!.IsEstimate, Is.True);
            Assert.That(estimate.Budget.BudgetBytes, Is.EqualTo(6 * GiB));
            Assert.That(Probe(broken, Dml(0, 0, DiscreteLuid)).Query().Reason, Is.EqualTo(GpuBudgetUnavailableReason.QueryFailed));
        });
    }

    [Test]
    public void WithoutWindowsOrWithoutDirectMlThereIsNoBudgetAndDxgiIsNotQueried()
    {
        var dxgi = new FakeDxgi(new DxgiAdapterInfo(0, DiscreteLuid, "GPU", 8 * GiB) { BudgetBytes = 8 * GiB, CurrentUsageBytes = 0 });
        var linux = new DxgiGpuMemoryBudgetProbe(dxgi, () => [Dml(8 * GiB, 0, DiscreteLuid)], () => false).Query();
        var cpuOnly = new DxgiGpuMemoryBudgetProbe(dxgi, () => [new OnnxEpDevice("CPUExecutionProvider", AiAccelerationMode.Cpu, "CPU")], () => true).Query();
        var cuda = new DxgiGpuMemoryBudgetProbe(dxgi, () => [new OnnxEpDevice("CUDAExecutionProvider", AiAccelerationMode.Gpu, "GPU", 8 * GiB, 0)], () => true).Query();
        Assert.Multiple(() =>
        {
            Assert.That(linux.Reason, Is.EqualTo(GpuBudgetUnavailableReason.NotWindows));
            Assert.That(cpuOnly.Reason, Is.EqualTo(GpuBudgetUnavailableReason.NoDirectMlDevice));
            Assert.That(cuda.Reason, Is.EqualTo(GpuBudgetUnavailableReason.NoDirectMlDevice), "CUDA não serve ao agente DirectML.");
            Assert.That(dxgi.Calls, Is.Zero);
        });
    }

    [TestCase("4294967297", 4294967297UL)]
    [TestCase("0x10000C4D5", 0x10000C4D5UL)]
    [TestCase(" 42 ", 42UL)]
    [TestCase("", null)]
    [TestCase("abc", null)]
    public void TheWinMlLuidMetadataIsParsedAsDecimalOrHexadecimal(string text, ulong? expected) =>
        Assert.That(OnnxHardwareProbe.ParseLuid(text), Is.EqualTo(expected));

    [Test]
    public void LinuxMemAvailableIsReadInKilobytes()
    {
        Assert.Multiple(() =>
        {
            Assert.That(SystemMemoryProbe.ParseMemAvailable(["MemTotal: 100 kB", "MemAvailable:     2048 kB"]), Is.EqualTo(2048L * 1024));
            Assert.That(SystemMemoryProbe.ParseMemAvailable(["MemTotal: 100 kB"]), Is.Null);
            Assert.That(SystemMemoryProbe.ParseMemAvailable(["MemAvailable: x kB"]), Is.Null);
        });
    }
}
