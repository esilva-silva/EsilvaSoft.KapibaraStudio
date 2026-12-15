using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.Core;

/// <summary>
/// Portable, optional database definitions carried separately from collection documents.
/// This contract is additive; older logical-export manifest readers may ignore it.
/// </summary>
public sealed record DatabaseDefinitionManifest(
    int SchemaVersion,
    IReadOnlyList<CollectionDefinitionSnapshot> Collections,
    IReadOnlyList<ViewDefinitionSnapshot> Views)
{
    public const int CurrentSchemaVersion = 1;

    public DatabaseDefinitionManifest Validate()
    {
        if (SchemaVersion != CurrentSchemaVersion)
        {
            throw new ArgumentOutOfRangeException(nameof(SchemaVersion), "A versão das definições do banco não é suportada.");
        }

        ArgumentNullException.ThrowIfNull(Collections);
        ArgumentNullException.ThrowIfNull(Views);

        var collectionNames = new HashSet<string>(StringComparer.Ordinal);
        foreach (var collection in Collections)
        {
            collection.Validate();
            if (!collectionNames.Add(collection.Name))
            {
                throw new ArgumentException("O pacote contém definições duplicadas para uma coleção.", nameof(Collections));
            }
        }

        var viewNames = new HashSet<string>(StringComparer.Ordinal);
        foreach (var view in Views)
        {
            view.Validate();
            if (!viewNames.Add(view.Name) || collectionNames.Contains(view.Name))
            {
                throw new ArgumentException("O pacote contém nomes de view duplicados ou em colisão com coleções.", nameof(Views));
            }
        }

        var knownSources = new HashSet<string>(collectionNames, StringComparer.Ordinal);
        knownSources.UnionWith(viewNames);
        foreach (var view in Views)
        {
            if (!knownSources.Contains(view.ViewOn))
            {
                throw new ArgumentException("Uma view depende de uma coleção ou view ausente no pacote.", nameof(Views));
            }
        }

        EnsureAcyclicViews(Views);
        return this;
    }

    private static void EnsureAcyclicViews(IReadOnlyList<ViewDefinitionSnapshot> views)
    {
        var viewNames = views.Select(view => view.Name).ToHashSet(StringComparer.Ordinal);
        var byName = views.ToDictionary(view => view.Name, StringComparer.Ordinal);
        var visited = new HashSet<string>(StringComparer.Ordinal);
        var active = new HashSet<string>(StringComparer.Ordinal);

        foreach (var name in viewNames)
        {
            Visit(name);
        }

        void Visit(string name)
        {
            if (visited.Contains(name))
            {
                return;
            }

            if (!active.Add(name))
            {
                throw new ArgumentException("O pacote contém dependências cíclicas entre views.", nameof(views));
            }

            var source = byName[name].ViewOn;
            if (viewNames.Contains(source))
            {
                Visit(source);
            }

            active.Remove(name);
            visited.Add(name);
        }
    }
}
