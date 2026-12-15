using System.Globalization;
using System.Reflection;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Completion;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Context;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Facts;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests.Facts;

/// <summary>Fonte "aprendida" que responde fora de ordem: se o seletor for determinístico, isso não aparece.</summary>
internal sealed class ShuffledLearnedSource : IAiFactSource
{
    private int _turn;
    public AiFactOrigin Origin => AiFactOrigin.LearnedSchema;
    public AiFactKind ProvidedKinds => AiFactKind.LearnedFieldSchema;

    public void Collect(AiFactRequest request, AiFactScope scope, ICollection<AiFact> facts, CancellationToken cancellationToken)
    {
        if (scope.Kind != AiFactScopeKind.Collection) return;
        string[] names = ["zeta", "alfa", "meio"];
        foreach (var name in _turn++ % 2 == 0 ? names : names.Reverse())
            facts.Add(new(AiFactKind.LearnedFieldSchema, AiFactOrigin.LearnedSchema, scope, new(name) { Confidence = 0.5 }));
    }
}
