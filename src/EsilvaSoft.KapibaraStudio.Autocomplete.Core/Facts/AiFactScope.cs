using System.Numerics;

namespace EsilvaSoft.KapibaraStudio.Autocomplete.Core.Facts;

/// <summary>
/// Escopo de um fato. Coleção nomeada ou documento/aba; nunca "o banco", porque um banco com dezenas de coleções não
/// é contexto relevante para um cursor que está dentro de uma delas.
/// </summary>
public sealed record AiFactScope
{
    private AiFactScope(AiFactScopeKind kind, string database, string collection, string documentId)
    {
        Kind = kind;
        Database = database;
        Collection = collection;
        DocumentId = documentId;
    }

    public AiFactScopeKind Kind { get; }
    /// <summary>Banco da coleção; vazio em escopo de documento.</summary>
    public string Database { get; }
    /// <summary>Coleção alvo do fato; vazio em escopo de documento.</summary>
    public string Collection { get; }
    /// <summary>Identidade da aba/documento; vazio em escopo de coleção.</summary>
    public string DocumentId { get; }

    /// <summary>Chave textual estável, usada para ordenação determinística e comparação de escopo.</summary>
    public string Key => Kind == AiFactScopeKind.Collection ? "collection:" + Database + "." + Collection : "document:" + DocumentId;

    public static AiFactScope ForCollection(string database, string collection)
    {
        ArgumentNullException.ThrowIfNull(database);
        ArgumentException.ThrowIfNullOrEmpty(collection);
        return new(AiFactScopeKind.Collection, database, collection, "");
    }

    public static AiFactScope ForDocument(string documentId)
    {
        ArgumentException.ThrowIfNullOrEmpty(documentId);
        return new(AiFactScopeKind.Document, "", "", documentId);
    }
}
