using System.Globalization;
using System.Text;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Facts;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.Application.AiContext;

/// <summary>
/// Monta o prompt final sob orçamento: corta por estimativa, autoriza por contagem exata e registra apenas o número
/// de tokens.
/// </summary>
/// <remarks>
/// <para><strong>Duas contagens, dois papéis.</strong> Contar-para-cortar usa <see cref="ITokenEstimator"/> sobre o
/// texto do editor e <see cref="TokenizedBlockCache"/> sobre as linhas de fato; nenhuma dessas contagens autoriza
/// nada. Contar-para-autorizar é <see cref="ITokenCounter.Count"/> sobre o prefixo final inteiro e sobre o sufixo
/// final inteiro — exatamente as duas parcelas da invariante da fase, e exatamente os dois textos que o
/// <c>QwenFimPromptBuilder</c> vai tokenizar em seguida. O pipeline age <em>acima</em> desse construtor e nunca o
/// substitui: ele entrega textos, não identificadores.</para>
/// <para><strong>O cache nunca monta prompt.</strong> Nada aqui concatena identificadores de tokens; o
/// <see cref="TokenizedBlockCache"/> é consultado só por contagens de bloco, e o texto final é sempre tokenizado
/// inteiro, uma vez por passe de autorização.</para>
/// <para><strong>Privacidade.</strong> O texto da aba nunca entra no cache de blocos — apenas as linhas de fato, que
/// por construção carregam só nomes e estatísticas. Assim nenhum trecho do editor sobrevive à chamada, nem mesmo como
/// chave de dicionário. Ver <see cref="AiPromptResult"/>.</para>
/// <para>Instância não é segura para uso concorrente, como o cache que ela recebe.</para>
/// </remarks>
public sealed class AiContextPipeline
{
    /// <summary>Fração da janela mantida a cada passo de encolhimento; corte geométrico, determinístico.</summary>
    public const double WindowShrinkFactor = 0.75;

    private readonly IAiContextContract _contract;
    private readonly ITokenCounter _counter;
    private readonly ITokenEstimator _estimator;
    private readonly TokenizedBlockCache _cache;

    /// <summary>Cria o pipeline para um modelo: contrato, contador exato, estimador calibrado e cache de blocos.</summary>
    /// <param name="contract">Contrato resolvido por <see cref="AiContextContractResolver"/>.</param>
    /// <param name="counter">Contador exato sobre o tokenizer real do modelo.</param>
    /// <param name="estimator">Estimativa barata, calibrada por <see cref="TokenRatioCalibration"/>.</param>
    /// <param name="cache">Cache de contagens de blocos estáveis; reaproveitado entre chamadas.</param>
    public AiContextPipeline(IAiContextContract contract, ITokenCounter counter, ITokenEstimator estimator, TokenizedBlockCache cache)
    {
        ArgumentNullException.ThrowIfNull(contract);
        ArgumentNullException.ThrowIfNull(counter);
        ArgumentNullException.ThrowIfNull(estimator);
        ArgumentNullException.ThrowIfNull(cache);
        _contract = contract;
        _counter = counter;
        _estimator = estimator;
        _cache = cache;
    }

    /// <summary>Contrato em uso.</summary>
    public IAiContextContract Contract => _contract;

    /// <summary>
    /// Monta o prompt. Devolve <see cref="AiPromptResult.Success"/> falso — nunca uma exceção — quando não há mais
    /// nada para cortar e a contagem exata ainda estoura.
    /// </summary>
    /// <param name="request">Aba, fatos e orçamento.</param>
    public AiPromptResult Build(AiPromptRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var built = _contract.Build(request.Snapshot, request.Settings);
        var text = AiContextPipelineEditorText.For(request, built);
        var lines = RenderFacts(request.Facts);
        var state = new AiContextCutState(lines.Count, text.Prefix.Length, text.Suffix.Length);
        var available = request.Budget.AvailableTokens;

        // Contar-para-cortar: barato, sem gerar o prompt final, só para chegar perto do orçamento.
        while (Estimate(built, text, lines, state) > available && state.TryCut()) { }

        // Contar-para-autorizar: o único número que decide.
        var passes = 0;
        while (true)
        {
            var prefix = ComposePrefix(built, text, lines, state);
            var suffix = Window(text.Suffix, state.SuffixCharacters, fromEnd: false);
            passes++;
            var exact = _counter.Count(prefix).Tokens + _counter.Count(suffix).Tokens;
            if (request.Budget.Fits(exact))
            {
                var result = AiPromptResult.Accepted(prefix, suffix, _contract.ContractId, exact, request.FormatCost,
                    state.KeptFacts, lines.Count - state.KeptFacts, state.PrefixCharacters, state.SuffixCharacters, passes);
                AutocompleteMetrics.InferencePromptTokens.Record(result.AuthorizedTokens,
                    new KeyValuePair<string, object?>("contract", _contract.ContractId));
                return result;
            }

            if (!state.TryCut()) return AiPromptResult.Rejected(_contract.ContractId, lines.Count, passes);
        }
    }

    private int Estimate(AutocompleteRequest built, AiContextPipelineEditorText text, IReadOnlyList<string> lines, AiContextCutState state)
    {
        var facts = state.KeptFacts == 0 ? 0 : _cache.CountCombined([.. lines.Take(state.KeptFacts)]).Tokens;
        var header = state.KeptFacts == 0 ? 0 : _estimator.Estimate(FactBlockFrame);
        var prefix = _estimator.Estimate(AutocompleteContextBuilder.ModelPrefix(built with { Prefix = "" }))
            + _estimator.Estimate(Window(text.Prefix, state.PrefixCharacters, fromEnd: true));
        return facts + header + prefix + _estimator.Estimate(Window(text.Suffix, state.SuffixCharacters, fromEnd: false));
    }

    private static string ComposePrefix(AutocompleteRequest built, AiContextPipelineEditorText text, IReadOnlyList<string> lines, AiContextCutState state)
    {
        var windowed = built with { Prefix = Window(text.Prefix, state.PrefixCharacters, fromEnd: true) };
        return FactBlock(lines, state.KeptFacts) + AutocompleteContextBuilder.ModelPrefix(windowed);
    }

    /// <summary>
    /// Recorta a janela sem partir par substituto UTF-16: o prefixo mantém o que está colado ao cursor, o sufixo
    /// mantém o que vem logo depois dele.
    /// </summary>
    private static string Window(string text, int characters, bool fromEnd)
    {
        if (characters >= text.Length) return text;
        if (characters <= 0) return "";
        if (!fromEnd)
        {
            var end = characters;
            if (char.IsHighSurrogate(text[end - 1])) end--;
            return text[..end];
        }

        var start = text.Length - characters;
        if (char.IsLowSurrogate(text[start])) start++;
        return text[start..];
    }

    private const string FactBlockFrame = "/* Contexto do catálogo (apenas nomes e estatísticas):\n*/\n";

    private static string FactBlock(IReadOnlyList<string> lines, int kept)
    {
        if (kept <= 0) return "";
        var block = new StringBuilder("/* Contexto do catálogo (apenas nomes e estatísticas):\n");
        for (var i = 0; i < kept; i++) block.Append(lines[i]).Append('\n');
        return block.Append("*/\n").ToString();
    }

    /// <summary>
    /// Serializa cada fato em uma linha estável. Só nome, tipo lógico, estatísticas e rótulos curtos entram — é o que
    /// o <c>AiFactPayload</c> carrega, e nenhum valor de documento existe para vazar.
    /// </summary>
    private static List<string> RenderFacts(AiFactSet facts)
    {
        var lines = new List<string>(facts.Count);
        foreach (var fact in facts)
        {
            var line = new StringBuilder();
            line.Append(Label(fact.Kind)).Append(' ').Append(fact.Scope.Key).Append(' ').Append(fact.Payload.Name);
            if (!string.IsNullOrEmpty(fact.Payload.LogicalType)) line.Append(": ").Append(fact.Payload.LogicalType);
            if (fact.Payload.Values.Count > 0) line.Append(" [").Append(string.Join(", ", fact.Payload.Values)).Append(']');
            if (fact.Payload.Presence is { } presence) line.Append(" presenca=").Append(presence.ToString("0.##", CultureInfo.InvariantCulture));
            if (fact.Payload.Confidence is { } confidence) line.Append(" confianca=").Append(confidence.ToString("0.##", CultureInfo.InvariantCulture));
            if (!string.IsNullOrEmpty(fact.Payload.Detail)) line.Append(" -- ").Append(fact.Payload.Detail);
            lines.Add(line.Replace("*/", "* /").ToString());
        }

        return lines;
    }

    private static string Label(AiFactKind kind) => kind switch
    {
        AiFactKind.FieldSchema => "campo",
        AiFactKind.LearnedFieldSchema => "campo~",
        AiFactKind.Collection => "colecao",
        AiFactKind.Operator => "operador",
        AiFactKind.LocalVariable => "variavel",
        _ => "fato"
    };
}
