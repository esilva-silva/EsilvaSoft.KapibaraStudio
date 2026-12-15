namespace EsilvaSoft.KapibaraStudio.Core;

/// <summary>Per-definition outcomes, including collisions and dependency failures.</summary>
public sealed record DatabaseDefinitionRestoreReport(IReadOnlyList<DatabaseDefinitionRestoreItem> Items)
{
    public DatabaseDefinitionRestoreReport Validate()
    {
        ArgumentNullException.ThrowIfNull(Items);
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in Items)
        {
            item.Validate();
            if (!ids.Add(item.Id))
            {
                throw new ArgumentException("O relatório contém identificadores de item duplicados.", nameof(Items));
            }
        }

        var byId = Items.ToDictionary(item => item.Id, StringComparer.Ordinal);
        foreach (var item in Items)
        {
            foreach (var dependencyId in item.DependsOn)
            {
                if (!byId.ContainsKey(dependencyId))
                {
                    throw new ArgumentException("O relatório referencia uma dependência ausente.", nameof(Items));
                }
            }
        }

        EnsureAcyclicDependencies(byId);
        return this;
    }

    private static void EnsureAcyclicDependencies(IReadOnlyDictionary<string, DatabaseDefinitionRestoreItem> items)
    {
        var visited = new HashSet<string>(StringComparer.Ordinal);
        var active = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in items.Keys)
        {
            Visit(id);
        }

        void Visit(string id)
        {
            if (visited.Contains(id))
            {
                return;
            }

            if (!active.Add(id))
            {
                throw new ArgumentException("O relatório contém dependências cíclicas.", nameof(items));
            }

            foreach (var dependency in items[id].DependsOn)
            {
                Visit(dependency);
            }

            active.Remove(id);
            visited.Add(id);
        }
    }
}
