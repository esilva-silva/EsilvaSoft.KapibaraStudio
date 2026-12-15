using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using Microsoft.ML.OnnxRuntimeGenAI;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;

internal sealed class UnsupportedPromptBuilder : ICompletionPromptBuilder
{
    public IReadOnlyList<int> Build(string prefix, string suffix, int contextTokens, ITokenizer tokenizer) =>
        throw new NotSupportedException("Qwen3 requer mensagens de chat ou tokens de prompt.");
}
