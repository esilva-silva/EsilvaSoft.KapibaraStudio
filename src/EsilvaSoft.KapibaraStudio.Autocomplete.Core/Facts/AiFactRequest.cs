using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Completion;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Context;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Autocomplete.Core.Facts;

/// <summary>
/// Tudo o que a seleção de fatos pode olhar, capturado antes de sair da thread do editor. A aba é parte do pedido
/// (<see cref="DocumentId"/>) justamente para que nenhum fato de um documento possa ser atribuído a outro.
/// </summary>
public sealed record AiFactRequest
{
    public AiFactRequest(string documentId, CompletionContext context)
    {
        ArgumentException.ThrowIfNullOrEmpty(documentId);
        ArgumentNullException.ThrowIfNull(context);
        DocumentId = documentId;
        Context = context;
    }

    /// <summary>Identidade da aba/documento que originou o pedido.</summary>
    public string DocumentId { get; }

    /// <summary>Contexto do cursor; <see cref="CompletionContext.Scope"/> define a coleção alvo.</summary>
    public CompletionContext Context { get; }

    /// <summary>Perfil capturado, sem credenciais resolvidas; sem ele o catálogo não responde metadados.</summary>
    public ConnectionProfile? Connection { get; init; }

    /// <summary>Estágios já decodificados antes do cursor; é daqui que sai a exceção de escopo do <c>$lookup</c>.</summary>
    public IReadOnlyList<PipelineStage> Pipeline { get; init; } = [];

    /// <summary>Teto de fatos devolvidos; o corte fino por tokens é de quem monta o prompt.</summary>
    public int MaximumFacts { get; init; } = 200;

    /// <summary>Teto de coleções estrangeiras aceitas pela exceção de <c>$lookup</c>/<c>$unionWith</c>/<c>$graphLookup</c>.</summary>
    public int MaximumForeignCollections { get; init; } = 4;
}
