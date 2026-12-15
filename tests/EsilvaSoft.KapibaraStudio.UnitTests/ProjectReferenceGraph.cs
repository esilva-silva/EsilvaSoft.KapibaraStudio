using System.Xml.Linq;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class ProjectReferenceGraph
{
    private const string ResourcePrefix = "architecture/";
    private readonly Dictionary<string, XDocument> _projects;
    private readonly Dictionary<string, string[]> _references;

    internal ProjectReferenceGraph(IEnumerable<(string Path, XDocument Document)> projects)
    {
        _projects = projects.ToDictionary(project => Normalize(project.Path), project => project.Document, StringComparer.Ordinal);
        _references = _projects.ToDictionary(pair => pair.Key,
            pair => References(pair.Key, pair.Value, assemblyOnly: false)
                .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray(), StringComparer.Ordinal);
    }

    internal IEnumerable<string> ProjectPaths => _projects.Keys.Order(StringComparer.Ordinal);

    internal static ProjectReferenceGraph FromBuildResources()
    {
        var assembly = typeof(ProjectReferenceGraph).Assembly;
        return new(assembly.GetManifestResourceNames().Where(name => name.StartsWith(ResourcePrefix, StringComparison.Ordinal))
            .Select(name =>
            {
                using var stream = assembly.GetManifestResourceStream(name)
                    ?? throw new InvalidOperationException($"Recurso de arquitetura ausente: {name}");
                return (name[ResourcePrefix.Length..], XDocument.Load(stream));
            }));
    }

    internal IEnumerable<string> UnresolvedReferences() =>
        ProjectPaths.SelectMany(project => _references[project].Where(reference => !_projects.ContainsKey(reference))
            .Select(reference => $"{project} -> {reference}"));

    internal IEnumerable<string> PackageReferences(string project) =>
        Items(_projects[project], "PackageReference").SelectMany(Includes);

    internal IEnumerable<string> ReachableAssemblyProjects(string consumer)
    {
        var visited = new HashSet<string>(StringComparer.Ordinal) { consumer };
        var pending = new Queue<string>();
        pending.Enqueue(consumer);
        while (pending.TryDequeue(out var project))
        {
            foreach (var reference in References(project, _projects[project], assemblyOnly: true))
            {
                if (!visited.Add(reference)) continue;
                yield return reference;
                pending.Enqueue(reference);
            }
        }
    }

    internal IReadOnlyList<string> PathTo(string project, Func<string, bool> matches)
    {
        var visited = new HashSet<string>(StringComparer.Ordinal) { project };
        var paths = new Queue<string[]>();
        paths.Enqueue([project]);
        while (paths.TryDequeue(out var path))
        {
            foreach (var target in _references.GetValueOrDefault(path[^1]) ?? [])
            {
                if (!visited.Add(target)) continue;
                string[] next = [.. path, target];
                if (matches(target)) return next;
                paths.Enqueue(next);
            }
        }
        return [];
    }

    internal IReadOnlyList<string> FindCycle()
    {
        var completed = new HashSet<string>(StringComparer.Ordinal);
        var path = new List<string>();
        foreach (var project in ProjectPaths)
        {
            var cycle = FindFrom(project);
            if (cycle.Count != 0) return cycle;
        }
        return [];

        IReadOnlyList<string> FindFrom(string project)
        {
            var start = path.IndexOf(project);
            if (start >= 0) return [.. path.Skip(start), project];
            if (completed.Contains(project)) return [];
            path.Add(project);
            foreach (var target in _references.GetValueOrDefault(project) ?? [])
            {
                var cycle = FindFrom(target);
                if (cycle.Count != 0) return cycle;
            }
            path.RemoveAt(path.Count - 1);
            completed.Add(project);
            return [];
        }
    }

    // O manifesto guarda declarações literais de todas as variantes. Sem avaliar Conditions,
    // uma aresta condicional integra a união conservadora do grafo.
    private static IEnumerable<XElement> Items(XDocument project, string itemName) =>
        project.Descendants().Where(element => element.Name.LocalName == itemName);

    private static IEnumerable<string> Includes(XElement element) => ((string?)element.Attribute("Include") ?? "")
        .Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

    private static IEnumerable<string> References(string project, XDocument document, bool assemblyOnly) =>
        Items(document, "ProjectReference").Where(item => !assemblyOnly || !BuildOrderOnly(item)).SelectMany(Includes)
            .Select(reference => Resolve(project, reference));

    private static bool BuildOrderOnly(XElement item) =>
        string.Equals((string?)item.Attribute("ReferenceOutputAssembly"), "false", StringComparison.OrdinalIgnoreCase) ||
        item.Elements().Any(metadata => metadata.Name.LocalName == "ReferenceOutputAssembly" &&
            metadata.Attribute("Condition") is null && string.Equals(metadata.Value.Trim(), "false", StringComparison.OrdinalIgnoreCase));

    private static string Normalize(string path) => path.Replace('\\', '/');

    // URI virtual para resolver ./ e ../ de modo idêntico nos dois sistemas, sem acessar a rede.
    private static string Resolve(string project, string relative) =>
        Uri.UnescapeDataString(new Uri(new Uri($"https://projects.test/{project}"), Normalize(relative)).AbsolutePath).TrimStart('/');
}
