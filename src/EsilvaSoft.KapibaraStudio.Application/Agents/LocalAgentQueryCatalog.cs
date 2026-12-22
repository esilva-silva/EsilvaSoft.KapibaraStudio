using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using static EsilvaSoft.KapibaraStudio.Application.Agents.LocalAgentQueryValidator;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

internal sealed class LocalAgentQueryCatalog
{
    public LocalAgentQueryCatalog(LanguageDefinition definition)
    {
        Definition = definition;
        Operators = definition.OfKinds(OperatorKinds).GroupBy(static symbol => symbol.Name, StringComparer.Ordinal)
            .ToDictionary(static group => group.Key, static group => group.Aggregate(SymbolKinds.None, static (all, symbol) => all | symbol.Kind.ToFlag()),
                StringComparer.Ordinal);
    }

    public LanguageDefinition Definition { get; }
    public Dictionary<string, SymbolKinds> Operators { get; }

    public IEnumerable<string> Named(SymbolKinds kinds) => Operators.Where(item => (item.Value & kinds) != 0).Select(static item => item.Key);
}
