using System.Numerics;

namespace EsilvaSoft.KapibaraStudio.Autocomplete.Core.Facts;


/// <summary>
/// Um fato imutável sobre o contexto, pronto para virar texto de prompt. Sempre tem proveniência
/// (<see cref="Origin"/>) e escopo (<see cref="Scope"/>): um fato órfão não pode ser filtrado por privacidade e por
/// isso não existe. O <see cref="Payload"/> carrega apenas nomes e estatísticas — nunca documentos, nunca valores de
/// amostra.
/// </summary>
public sealed record AiFact
{
    public AiFact(AiFactKind kind, AiFactOrigin origin, AiFactScope scope, AiFactPayload payload)
    {
        if (kind == AiFactKind.None || BitOperations.PopCount((uint)kind) != 1)
            throw new ArgumentOutOfRangeException(nameof(kind), kind, "Um fato tem exatamente uma categoria; combinações servem só para filtrar conjuntos.");
        if (origin == AiFactOrigin.Unspecified)
            throw new ArgumentOutOfRangeException(nameof(origin), origin, "Todo fato precisa declarar de onde veio.");
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(payload);
        Kind = kind;
        Origin = origin;
        Scope = scope;
        Payload = payload;
    }

    public AiFactKind Kind { get; }
    public AiFactOrigin Origin { get; }
    public AiFactScope Scope { get; }
    public AiFactPayload Payload { get; }
}
