namespace EsilvaSoft.KapibaraStudio.Autocomplete.Core.Facts;


/// <summary>A que o fato pertence: uma coleção nomeada ou apenas o documento/aba que o originou.</summary>
public enum AiFactScopeKind
{
    /// <summary>Fato de uma coleção específica; nunca do banco inteiro.</summary>
    Collection,
    /// <summary>Fato local da aba: não sobrevive à troca de documento nem vaza para outra aba.</summary>
    Document
}
