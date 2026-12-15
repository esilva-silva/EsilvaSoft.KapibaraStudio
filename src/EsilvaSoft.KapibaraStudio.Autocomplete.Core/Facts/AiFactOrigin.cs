namespace EsilvaSoft.KapibaraStudio.Autocomplete.Core.Facts;


/// <summary>
/// Proveniência obrigatória de um fato. Registrar a origem é requisito de privacidade: nenhum fato entra no prompt sem
/// que se saiba de onde veio.
/// </summary>
public enum AiFactOrigin
{
    /// <summary>Valor inválido; existe apenas para que o <c>default</c> não passe por uma origem real.</summary>
    Unspecified = 0,
    /// <summary>Catálogo de conhecimento da Fase 1 (validator, índices, amostragem já em memória).</summary>
    CatalogSchema,
    /// <summary>Schema aprendido e persistido; participa como metadado probabilístico, sem valores.</summary>
    LearnedSchema,
    /// <summary>Sintaxe do próprio editor: pipeline, operadores e declarações da aba atual.</summary>
    EditorSyntax
}
