using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using System.Globalization;
using System.Runtime.InteropServices;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using Microsoft.ML.OnnxRuntime;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;

/// <summary>Reports what the ONNX Runtime of this build exposes on this machine, so the UI never promises an absent backend.</summary>
public sealed class OnnxHardwareProbe : IAiHardwareProbe
{
    private static readonly Lazy<bool> QnnRegistration = new(RegisterQnn, LazyThreadSafetyMode.ExecutionAndPublication);
    private readonly Lazy<IReadOnlyList<AiHardwareDevice>> _devices = new(Detect, LazyThreadSafetyMode.ExecutionAndPublication);

    public Task<IReadOnlyList<AiHardwareDevice>> GetAvailableHardwareAsync(CancellationToken cancellationToken = default) =>
        _devices.IsValueCreated ? Task.FromResult(_devices.Value) : Task.Run(() => _devices.Value, cancellationToken);

    public static IReadOnlyList<AiHardwareDevice> Detect()
    {
        try
        {
            var environment = OrtEnv.Instance();
            environment.DisableTelemetryEvents();
            _ = QnnRegistration.Value;
            var providers = environment.GetAvailableProviders();
            IReadOnlyList<OnnxEpDevice> devices;
            // Device enumeration needs a recent native runtime; provider names alone remain a valid, less detailed answer.
            try { devices = environment.GetEpDevices().Select(ToDevice).ToArray(); }
            catch (Exception ex) when (ex is OnnxRuntimeException or EntryPointNotFoundException or NotSupportedException) { devices = []; }
            var result = Describe(providers, devices);
            var adapters = new DxgiGpuMemoryBudgetProbe(devices: () => devices).Enumerate();
            if (adapters.Count == 0) return result;
            return result.SelectMany(device => device.Provider == "DirectML"
                ? adapters.Select(adapter => device with { DeviceKey = adapter.DeviceKey, Name = adapter.Description,
                    MemoryBytes = adapter.DedicatedVideoMemoryBytes, Vendor = devices.FirstOrDefault(ep => ep.Luid == adapter.Luid)?.Vendor })
                : [device]).ToArray();
        }
        catch (Exception ex) when (ex is OnnxRuntimeException or DllNotFoundException or EntryPointNotFoundException or TypeInitializationException or BadImageFormatException)
        {
            return Describe([], []);
        }
    }

    /// <summary>EP devices of this runtime, with DXGI adapter number and LUID when WinML reports them; empty when unsupported.</summary>
    public static IReadOnlyList<OnnxEpDevice> EnumerateDevices()
    {
        try
        {
            var environment = OrtEnv.Instance();
            return environment.GetEpDevices().Select(ToDevice).ToArray();
        }
        catch (Exception ex) when (ex is OnnxRuntimeException or DllNotFoundException or EntryPointNotFoundException or NotSupportedException
            or TypeInitializationException or BadImageFormatException)
        {
            return [];
        }
    }

    /// <summary>WinML writes the adapter LUID as a decimal 64-bit value; a hexadecimal form is accepted too.</summary>
    public static ulong? ParseLuid(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        text = text.Trim();
        if (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            return ulong.TryParse(text.AsSpan(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var hex) ? hex : null;
        return ulong.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : null;
    }

    private static bool RegisterQnn()
    {
        if (!OperatingSystem.IsWindows() || RuntimeInformation.ProcessArchitecture != Architecture.Arm64) return false;
        try
        {
            var environment = OrtEnv.Instance();
            var path = Path.Combine(AppContext.BaseDirectory, "onnxruntime_providers_qnn.dll");
            if (!File.Exists(path) || (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0) return false;
            environment.RegisterExecutionProviderLibrary("QNNExecutionProvider", path);
            return true;
        }
        catch (Exception ex) when (ex is OnnxRuntimeException or IOException or UnauthorizedAccessException or DllNotFoundException or EntryPointNotFoundException or BadImageFormatException or NotSupportedException)
        {
            return false;
        }
    }

    public static bool IsQualcommVendor(string? vendor) =>
        vendor?.Trim().StartsWith("Qualcomm", StringComparison.OrdinalIgnoreCase) == true;

    public static void RequireHtpPlatform()
    {
        if (!OperatingSystem.IsWindows() || RuntimeInformation.ProcessArchitecture != Architecture.Arm64)
            throw new AiProviderUnavailableException(AiAccelerationMode.Npu, "O pipeline HTP exige Windows ARM64.");
    }

    /// <summary>Describes configured providers reported by the runtime; NPU requires an enumerated NPU device.</summary>
    public static IReadOnlyList<AiHardwareDevice> Describe(IReadOnlyCollection<string> providers, IReadOnlyList<OnnxEpDevice> devices)
    {
        ArgumentNullException.ThrowIfNull(providers);
        ArgumentNullException.ThrowIfNull(devices);
        var result = new List<AiHardwareDevice>();
        foreach (var kind in new[] { AiAccelerationMode.Cpu, AiAccelerationMode.Gpu, AiAccelerationMode.Npu })
        {
            var added = false;
            foreach (var descriptor in OnnxExecutionProviders.Known.Where(descriptor => descriptor.Kind == kind
                && (providers.Contains(descriptor.OrtName) || devices.Any(device => device.ExecutionProvider == descriptor.OrtName))))
            {
                var reported = devices.Where(device => device.ExecutionProvider == descriptor.OrtName).ToArray();
                // OpenVINO, for example, also exposes CPU and GPU devices: only a device of this kind counts. With an integrated
                // and a discrete GPU, DXGI adapter 0 can be the integrated one; DirectML runs on the high-performance adapter,
                // so the device with the most dedicated memory is the one shown and used for the budget profile.
                var device = reported.Where(device => device.Kind == kind)
                    .OrderByDescending(device => device.MemoryBytes ?? -1).ThenBy(device => device.AdapterIndex ?? int.MaxValue).FirstOrDefault();
                if (device is null && (kind == AiAccelerationMode.Npu || reported.Length > 0)) continue;
                result.Add(new(kind, descriptor.DisplayName, device?.Description ?? LocalAiStatusFormatter.HardwareLabel(kind), true) { MemoryBytes = device?.MemoryBytes, Vendor = device?.Vendor });
                added = true;
            }
            if (!added)
                result.Add(new(kind, "", LocalAiStatusFormatter.HardwareLabel(kind), false)
                {
                    Reason = kind switch
                    {
                        AiAccelerationMode.Cpu => "ONNX Runtime não foi carregado neste processo.",
                        AiAccelerationMode.Gpu => "Nenhum provider de GPU (DirectML ou CUDA) disponível nesta distribuição ou máquina.",
                        _ => "Nenhum provider de NPU (QNN, OpenVINO ou VitisAI) disponível nesta distribuição ou máquina."
                    }
                });
        }
        return result;
    }

    private static OnnxEpDevice ToDevice(OrtEpDevice device)
    {
        var hardware = device.HardwareDevice;
        var metadata = hardware.Metadata.Entries;
        var kind = hardware.Type switch
        {
            OrtHardwareDeviceType.GPU => AiAccelerationMode.Gpu,
            OrtHardwareDeviceType.NPU => AiAccelerationMode.Npu,
            _ => AiAccelerationMode.Cpu
        };
        var description = metadata.TryGetValue("Description", out var text) && !string.IsNullOrWhiteSpace(text) ? text.Trim() : hardware.Vendor?.Trim();
        long? memory = metadata.TryGetValue("DxgiVideoMemory", out var video)
            && long.TryParse(video.Split(' ', 2)[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var megabytes) ? megabytes * 1024 * 1024 : null;
        int? adapter = metadata.TryGetValue("DxgiAdapterNumber", out var number)
            && int.TryParse(number, NumberStyles.Integer, CultureInfo.InvariantCulture, out var index) ? index : null;
        var luid = metadata.TryGetValue("LUID", out var luidText) ? ParseLuid(luidText) : null;
        return new(device.EpName, kind, description, memory, adapter) { Vendor = hardware.Vendor?.Trim(), Luid = luid };
    }
}
