using System.Globalization;

namespace EsilvaSoft.KapibaraStudio.LocalAi.Core;

/// <summary>
/// Decide se a concatenação de dois blocos já tokenizados separadamente pode ser aprovada como equivalente a
/// tokenizar o texto concatenado.
/// </summary>
/// <remarks>
/// Regra de ouro da fase: BPE não é composicional, logo <c>Encode(A) + Encode(B) ≠ Encode(A + B)</c> em geral.
/// Quando a fronteira não é aprovada, toda contagem obtida somando contagens de blocos deve ficar
/// <see cref="TokenCount.IsExact"/> falso.
/// </remarks>
public interface ITokenBoundaryOracle
{
    /// <summary>Verdadeiro somente quando a fronteira entre <paramref name="before"/> e <paramref name="after"/> é comprovadamente estável.</summary>
    /// <param name="before">Bloco à esquerda da fronteira (pode ser apenas a cauda dele).</param>
    /// <param name="after">Bloco à direita da fronteira (pode ser apenas a cabeça dele).</param>
    bool IsStableBoundary(ReadOnlySpan<char> before, ReadOnlySpan<char> after);
}
