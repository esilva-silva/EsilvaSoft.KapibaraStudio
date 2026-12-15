using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Benchmarks.Ai;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.SystemAdapters;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

/// <summary>
/// Abre a sessão real de um alvo: o mesmo <see cref="LocalAiModelService"/> sobre o mesmo
/// <see cref="OnnxLocalModelRuntime"/> da produção, com o tokenizador e o construtor de prompt do adaptador do
/// pacote — o caminho medido é o caminho que o usuário executa.
/// </summary>
internal sealed class RealSessionFactory(ILocalModelCatalog catalog, IAiHardwareProbe probe)
{
    public AiRuntimeSession Open(AiRuntimeTarget target)
    {
        ArgumentNullException.ThrowIfNull(target);
        var tools = new AdapterTools(target.PackagePath);
        return new(new LocalAiModelService(catalog, () => new OnnxLocalModelRuntime(hardware: probe, fileAccess: new LocalModelFileAccess()), probe),
            _ => tools.Tokenizer, tools.Builder, tools);
    }
}
