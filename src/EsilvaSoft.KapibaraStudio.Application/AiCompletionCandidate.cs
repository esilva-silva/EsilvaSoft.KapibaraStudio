using System.Runtime.CompilerServices;
using System.Text;
using EsilvaSoft.KapibaraStudio.Application.AiContext;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Facts;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.Application;

/// <summary>
/// Um candidato pronto para o editor: texto e só texto.
/// </summary>
/// <remarks>
/// <para><strong>Candidato seguro.</strong> Um <see cref="AiCompletionCandidate"/> só é construído depois de
/// <see cref="CompletionOutputProcessor.CleanStructured(string, string, InnerCloserContext?, out bool)"/>: sem segredo, sem marcador reservado, sem bloco cercado,
/// dentro do limite de tamanho e cortado na primeira fronteira estrutural violada. Ele nunca é um comando, uma
/// consulta a executar ou uma ação — quem o recebe insere texto.</para>
/// <para><strong>Privacidade.</strong> As métricas do candidato são números; o texto vive o tempo da chamada e não é
/// gravado em histórico, rascunho, log ou cache por esta camada.</para>
/// </remarks>
/// <param name="Text">Texto a inserir no ponto do cursor.</param>
public sealed record AiCompletionCandidate(string Text)
{
    /// <summary>Se a geração terminou por conta própria em vez de esbarrar no limite de tokens.</summary>
    public bool IsComplete { get; init; } = true;

    /// <summary>Contrato de contexto que serializou o prompt.</summary>
    public string ContractId { get; init; } = "";

    /// <summary>Tokens autorizados do prompt, medidos pelo pipeline de contexto.</summary>
    public int PromptTokens { get; init; }

    /// <summary>Tokens gerados pelo modelo.</summary>
    public int GeneratedTokens { get; init; }

    /// <summary>Tempo total da geração.</summary>
    public TimeSpan Elapsed { get; init; }

    /// <summary>Tempo até o primeiro token, quando o runtime o reporta.</summary>
    public TimeSpan? TimeToFirstToken { get; init; }
    public int PrefixCacheReusedTokens { get; init; }

    /// <summary>Provider efetivo da geração.</summary>
    public string Provider { get; init; } = "";

    /// <summary>Se <see cref="StructuralStopDetector"/> encurtou a saída do modelo.</summary>
    public bool TruncatedByStructuralStop { get; init; }

    /// <summary>
    /// A geração foi interrompida pelo limite rígido de espera e este candidato é o que já havia de válido. Sucesso
    /// parcial, e não falha: a prévia continua na tela e nada é descartado por causa do relógio.
    /// </summary>
    public bool TimedOut { get; init; }
}
