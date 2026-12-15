using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Syntax;

namespace EsilvaSoft.KapibaraStudio.Autocomplete.Core.Facts;

/// <summary>Resultado da busca: o statement inteiro escolhido, sua posição no histórico e a similaridade medida.</summary>
public sealed record SimilarStatement(int Index, string Text, double Similarity);
