using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.AiContext;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Facts;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.Benchmarks.Ai;


/// <summary>
/// Tudo que o harness precisa para medir um alvo: o serviço de modelo compartilhado e o tokenizador do pacote.
/// </summary>
/// <remarks>
/// O harness nunca constrói serviço nem runtime; recebe esta sessão pronta. É o que permite medir o caminho real
/// (<c>LocalAiModelService</c> sobre <c>OnnxLocalModelRuntime</c>) e o caminho falso com exatamente o mesmo código de
/// medição — e, ao mesmo tempo, mantém o harness livre do pacote ONNX.
/// </remarks>
/// <param name="models">Serviço de modelo, com a fila de prioridade e o cooldown reais.</param>
/// <param name="tokenizerFactory">Tokenizador do pacote, para a contagem exata do orçamento.</param>
/// <param name="promptBuilder">Construtor de prompt do formato; sem ele o runtime tokeniza por conta própria.</param>
/// <param name="owned">Recurso extra a liberar junto com a sessão.</param>
public sealed class AiRuntimeSession(ILocalAiModelService models, Func<LocalModelDefinition, ITokenizer> tokenizerFactory,
    ICompletionPromptBuilder? promptBuilder = null, IDisposable? owned = null) : IAsyncDisposable
{
    /// <summary>Serviço de modelo do alvo.</summary>
    public ILocalAiModelService Models { get; } = models ?? throw new ArgumentNullException(nameof(models));

    /// <summary>Tokenizador do pacote.</summary>
    public Func<LocalModelDefinition, ITokenizer> TokenizerFactory { get; } =
        tokenizerFactory ?? throw new ArgumentNullException(nameof(tokenizerFactory));

    /// <summary>Construtor de prompt do formato, quando existe.</summary>
    public ICompletionPromptBuilder? PromptBuilder { get; } = promptBuilder;

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        await Models.DisposeAsync().ConfigureAwait(false);
        owned?.Dispose();
    }
}
