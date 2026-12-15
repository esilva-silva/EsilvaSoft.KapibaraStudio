using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.ML.OnnxRuntimeGenAI;
using System.Reflection;
using System.Runtime.InteropServices;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;


/// <summary>
/// Construtor de prompt que despacha para o formato do modelo, deduzido do tokenizador que o pipeline recebeu.
/// </summary>
/// <remarks>
/// O <see cref="ICompletionPromptBuilder"/> do pipeline é único, mas o formato não é: DeepSeek e Qwen têm marcadores
/// FIM diferentes. Como o tokenizador entregue pela fábrica identifica o pacote, o despacho por ele mantém prompt e
/// vocabulário do mesmo adaptador, sem alterar a assinatura que A41 fechou.
/// </remarks>
internal sealed class AdapterPromptBuilder(AdapterTokenizerFactory factory) : ICompletionPromptBuilder
{
    public IReadOnlyList<int> Build(string prefix, string suffix, int contextTokens, ITokenizer tokenizer) =>
        factory.BuilderFor(tokenizer).Build(prefix, suffix, contextTokens, tokenizer);
}
