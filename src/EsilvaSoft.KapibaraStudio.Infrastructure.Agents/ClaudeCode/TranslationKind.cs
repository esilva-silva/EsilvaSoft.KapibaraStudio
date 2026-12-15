using System.Globalization;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.ClaudeCode;

internal enum TranslationKind
{
    Continue,

    /// <summary>A linha não é um objeto JSON com <c>type</c>; descartada (conta no limite de linhas descartadas).</summary>
    Invalid,

    /// <summary><c>result</c> recebido: o turno terminou do ponto de vista da CLI.</summary>
    Result,

    /// <summary>Violação de contrato ou segurança: o turno é abortado e a árvore de processos encerrada.</summary>
    Abort,
}
