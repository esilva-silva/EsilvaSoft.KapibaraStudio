using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Completion;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Context;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Autocomplete.Core.Facts;


/// <summary>
/// Transforma um <see cref="AiFactRequest"/> no conjunto de fatos relevantes e dentro do escopo. Síncrono e sem I/O:
/// só enxerga o que já está em memória.
/// </summary>
public interface IRelevantContextSelector
{
    AiFactSet SelectFacts(AiFactRequest request, CancellationToken cancellationToken = default);
}
