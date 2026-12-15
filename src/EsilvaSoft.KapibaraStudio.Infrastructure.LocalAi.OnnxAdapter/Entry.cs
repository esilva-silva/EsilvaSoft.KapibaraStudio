using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.ML.OnnxRuntimeGenAI;
using System.Reflection;
using System.Runtime.InteropServices;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;

internal sealed record Entry(string Path, Model Session, ITokenizer Tokenizer, ICompletionPromptBuilder Builder)
{
    public void Dispose()
    {
        (Tokenizer as IDisposable)?.Dispose();
        Session.Dispose();
    }
}
