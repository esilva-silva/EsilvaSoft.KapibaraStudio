using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Benchmarks.Ai;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.SystemAdapters;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

/// <summary>
/// Tokenizador e construtor de prompt do pacote. Como o tokenizador do GenAI só existe preso a um
/// <c>Model</c>, esta classe abre uma sessão sem provider (CPU) apenas para obtê-lo — exatamente o que a
/// <c>AdapterTokenizerFactory</c> da produção faz, e pelo mesmo motivo: o orçamento da Fase 3 e o prompt
/// tokenizado precisam vir do vocabulário do pacote, não de outro.
/// </summary>
internal sealed class AdapterTools : IDisposable
{
    private readonly Microsoft.ML.OnnxRuntimeGenAI.Model _session;

    public AdapterTools(string path)
    {
        var validation = new LocalModelCatalog(fileAccess: new LocalModelFileAccess(), workspacePaths: new LocalWorkspacePathResolver()).ValidateAsync(path).GetAwaiter().GetResult();
        var model = validation.Model ?? throw new InvalidOperationException(validation.Status.Message);
        var adapter = ModelAdapters.For(model, ModelAdapters.CreateDefault(new LocalModelFileAccess()));
        using (var config = new Microsoft.ML.OnnxRuntimeGenAI.Config(path))
        {
            config.ClearProviders();
            _session = new(config);
        }
        Tokenizer = adapter.CreateTokenizer(_session, path);
        Builder = adapter.CreatePromptBuilder();
    }

    public ITokenizer Tokenizer { get; }

    public ICompletionPromptBuilder Builder { get; }

    public void Dispose()
    {
        (Tokenizer as IDisposable)?.Dispose();
        _session.Dispose();
    }
}
