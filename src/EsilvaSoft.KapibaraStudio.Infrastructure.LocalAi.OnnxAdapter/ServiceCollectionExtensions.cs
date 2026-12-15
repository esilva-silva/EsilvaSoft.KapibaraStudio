using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.ML.OnnxRuntimeGenAI;
using System.Reflection;
using System.Runtime.InteropServices;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddKapibaraStudioLocalAiInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<IReadOnlyList<IModelAdapter>>(provider => ModelAdapters.CreateDefault(
            provider.GetRequiredService<ILocalModelFileAccess>()));
        services.AddSingleton<ILocalModelCatalog>(provider => new LocalModelCatalog(
            adapters: provider.GetRequiredService<IReadOnlyList<IModelAdapter>>(),
            fileAccess: provider.GetRequiredService<ILocalModelFileAccess>(),
            workspacePaths: provider.GetRequiredService<ILocalWorkspacePaths>()));
        services.AddSingleton<IAiHardwareProbe, OnnxHardwareProbe>();
        services.AddSingleton<ISnapdragonRuntimeAvailability>(provider => new SnapdragonRuntimeAvailability(
            provider.GetRequiredService<IAiHardwareProbe>(), () =>
            {
                var access = provider.GetRequiredService<ILocalModelFileAccess>();
                var plugin = Path.Combine(AppContext.BaseDirectory, "onnxruntime_providers_qnn.dll");
                var version = typeof(ServiceCollectionExtensions).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
                    .FirstOrDefault(attribute => attribute.Key == "KapibaraGenAiPackageVersion")?.Value;
                return SnapdragonRuntimeAvailability.SupportsBuild(OperatingSystem.IsWindows(), RuntimeInformation.ProcessArchitecture == Architecture.Arm64,
                    version, access.FileExists(plugin) && access.GetFileLength(plugin) > 0);
            }));
        services.AddSingleton<IRemoteModelSource>(provider => new HuggingFaceModelSource(
            provider.GetRequiredService<IRemoteModelStorage>(), snapdragonRuntime: provider.GetRequiredService<ISnapdragonRuntimeAvailability>()));
        services.AddSingleton<ISnapdragonModelProvisioner>(provider => new SnapdragonModelProvisioner(
            provider.GetRequiredService<ISnapdragonRuntimeAvailability>(), provider.GetRequiredService<IRemoteModelSource>(),
            provider.GetRequiredService<IApplicationOperationService>()));
        // One model service shared by autocomplete, chat and the preferences window.
        services.AddSingleton<ILocalAiModelService>(provider => new LocalAiModelService(
            provider.GetRequiredService<ILocalModelCatalog>(),
            () => new OnnxLocalModelRuntime(provider.GetRequiredService<IAutocompleteDiagnostics>(), provider.GetRequiredService<IAiHardwareProbe>(),
                provider.GetRequiredService<ILocalModelFileAccess>(), provider.GetRequiredService<IReadOnlyList<IModelAdapter>>(),
                provider.GetRequiredService<IProcessMemorySnapshot>()),
            provider.GetRequiredService<IAiHardwareProbe>(),
            provider.GetRequiredService<IAutocompleteDiagnostics>(),
            provider.GetRequiredService<IApplicationOperationService>()));
        // DirectML agent profiles: live GPU budget (DXGI, Windows only), available memory, the profile coordinator the
        // local agent consults before loading, and the monitor that releases an idle model under memory pressure.
        services.AddSingleton<IGpuMemoryBudgetProbe>(_ => new DxgiGpuMemoryBudgetProbe());
        services.AddSingleton<ISystemMemoryProbe, SystemMemoryProbe>();
        services.AddSingleton(provider => new LocalAgentProfileCoordinator(provider.GetRequiredService<ILocalAiModelService>(),
            provider.GetRequiredService<IGpuMemoryBudgetProbe>(), provider.GetRequiredService<ISystemMemoryProbe>()));
        services.AddSingleton(provider => new LocalModelMemoryPressureMonitor(provider.GetRequiredService<ILocalAiModelService>(),
            provider.GetRequiredService<IGpuMemoryBudgetProbe>(), provider.GetRequiredService<ISystemMemoryProbe>()));
        // Tokenizer e construtor de prompt do formato saem do mesmo adaptador que o runtime usa, e de nenhum outro.
        services.AddSingleton<AdapterTokenizerFactory>();
        // A camada de geração compartilhada recebe o singleton acima; ela não constrói serviço nem runtime.
        services.AddSingleton(provider => new AiGenerationPipeline(
            provider.GetRequiredService<ILocalAiModelService>(),
            provider.GetRequiredService<AdapterTokenizerFactory>().Create,
            new AdapterPromptBuilder(provider.GetRequiredService<AdapterTokenizerFactory>()),
            provider.GetRequiredService<IAutocompleteDiagnostics>()));
        services.AddSingleton(provider => new AiCompletionProvider(provider.GetRequiredService<AiGenerationPipeline>()));
        services.AddSingleton<IAiCompletionProvider>(provider => provider.GetRequiredService<AiCompletionProvider>());
        return services;
    }
}
