using System.Globalization;
using System.Text;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Facts;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.Application.AiContext;

/// <summary>
/// Prompt final autorizado, ou a recusa tipada equivalente.
/// </summary>
/// <remarks>
/// <para><strong>Privacidade.</strong> <see cref="Prefix"/> e <see cref="Suffix"/> são efêmeros: existem para serem
/// entregues ao construtor de prompt do modelo na mesma chamada e nada mais. O pipeline não os grava em snapshot,
/// LiteDB, arquivo, log ou cache; o único dado que sobrevive à chamada é o <em>número</em> de tokens registrado em
/// <c>AutocompleteMetrics.InferencePromptTokens</c>. Um resultado de falha não carrega texto nenhum.</para>
/// </remarks>
public sealed record AiPromptResult
{
    private AiPromptResult() { }

    /// <summary>Verdadeiro quando a contagem exata coube no orçamento.</summary>
    public bool Success => Failure == AiPromptFailure.None;

    /// <summary>Motivo da recusa; <see cref="AiPromptFailure.None"/> em caso de sucesso.</summary>
    public AiPromptFailure Failure { get; private init; }

    /// <summary>Texto que vai antes do cursor, já cortado; vazio em caso de falha.</summary>
    public string Prefix { get; private init; } = "";

    /// <summary>Texto que vai depois do cursor, já cortado; vazio em caso de falha.</summary>
    public string Suffix { get; private init; } = "";

    /// <summary>Contrato que serializou o cabeçalho.</summary>
    public string ContractId { get; private init; } = "";

    /// <summary><c>Encode(Prefix).Count + Encode(Suffix).Count</c>, medido pelo tokenizer real do modelo.</summary>
    public int PromptTokens { get; private init; }

    /// <summary>O que entra de fato na janela do modelo: <see cref="PromptTokens"/> mais marcadores e BOS/EOS.</summary>
    public int AuthorizedTokens { get; private init; }

    /// <summary>Ocupação total da janela, incluindo a reserva de geração; nunca excede <c>ContextTokens</c>.</summary>
    public int TotalTokens { get; private init; }

    /// <summary>Fatos que sobreviveram ao corte.</summary>
    public int FactsIncluded { get; private init; }

    /// <summary>Fatos descartados por orçamento, do menos relevante para o mais relevante.</summary>
    public int FactsDropped { get; private init; }

    /// <summary>Caracteres mantidos da janela antes do cursor.</summary>
    public int PrefixCharacters { get; private init; }

    /// <summary>Caracteres mantidos da janela depois do cursor.</summary>
    public int SuffixCharacters { get; private init; }

    /// <summary>Quantas vezes a contagem exata precisou ser refeita depois do corte por estimativa.</summary>
    public int ExactCountPasses { get; private init; }

    internal static AiPromptResult Accepted(string prefix, string suffix, string contractId, int promptTokens,
        AiPromptFormatCost cost, int factsIncluded, int factsDropped, int prefixCharacters, int suffixCharacters, int passes) => new()
        {
            Failure = AiPromptFailure.None,
            Prefix = prefix,
            Suffix = suffix,
            ContractId = contractId,
            PromptTokens = promptTokens,
            AuthorizedTokens = promptTokens + cost.OverheadTokens,
            TotalTokens = promptTokens + cost.OverheadTokens + cost.ReservedCompletionTokens,
            FactsIncluded = factsIncluded,
            FactsDropped = factsDropped,
            PrefixCharacters = prefixCharacters,
            SuffixCharacters = suffixCharacters,
            ExactCountPasses = passes
        };

    internal static AiPromptResult Rejected(string contractId, int factsDropped, int passes) => new()
    {
        Failure = AiPromptFailure.BudgetExhausted,
        ContractId = contractId,
        FactsDropped = factsDropped,
        ExactCountPasses = passes
    };
}
