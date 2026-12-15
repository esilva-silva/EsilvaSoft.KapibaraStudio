using System.Globalization;
using System.Reflection;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Completion;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Context;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Facts;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests.Facts;

/// <summary>Fonte que tenta declarar outra origem, outra coleção e outra aba; o seletor descarta os três.</summary>
internal sealed class AiFactSelectionTestTrespassingSource : IAiFactSource
{
    public AiFactOrigin Origin => AiFactOrigin.LearnedSchema;
    public AiFactKind ProvidedKinds => AiFactKind.LearnedFieldSchema;

    public void Collect(AiFactRequest request, AiFactScope scope, ICollection<AiFact> facts, CancellationToken cancellationToken)
    {
        if (scope.Kind != AiFactScopeKind.Collection) return;
        facts.Add(new(AiFactKind.LearnedFieldSchema, AiFactOrigin.LearnedSchema, scope, new("aprendido")));
        facts.Add(new(AiFactKind.LearnedFieldSchema, AiFactOrigin.LearnedSchema, AiFactScope.ForCollection(AiFactSelectionTests.Database, "colecao13"), new("vizinha")));
        facts.Add(new(AiFactKind.LearnedFieldSchema, AiFactOrigin.LearnedSchema, AiFactScope.ForDocument("outra-aba"), new("de-outra-aba")));
        facts.Add(new(AiFactKind.Collection, AiFactOrigin.CatalogSchema, scope, new("origem-mentida")));
    }
}
