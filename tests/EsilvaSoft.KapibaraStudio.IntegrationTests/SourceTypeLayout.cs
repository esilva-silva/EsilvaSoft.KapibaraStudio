using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

internal static class SourceTypeLayout
{
    private static readonly string[] Roots = ["src", "tests", "tools", "eng"];
    private static readonly string[] DefaultSymbols = ["TRACE", "NET", "NET10_0"];
    private static readonly string[][] Configurations =
    [
        ["KAPILAB_BACKEND_CPU"],
        ["DEBUG", "KAPILAB_BACKEND_CPU"],
        ["KAPILAB_BACKEND_WINML"],
        ["DEBUG", "KAPILAB_BACKEND_WINML"],
        ["DEBUG", "KAPILAB_BACKEND_WINML", "ENABLE_CLAUDE_CODE_PANEL"],
        ["KAPILAB_BACKEND_CUDA"],
        ["DEBUG", "KAPILAB_BACKEND_CUDA"],
    ];

    private static readonly HashSet<string> ArtifactDirectories = new(StringComparer.OrdinalIgnoreCase)
    {
        "bin", "obj", "artifacts", "TestResults", "BenchmarkDotNet.Artifacts", ".codex-build", ".codex-test-build",
    };

    public static SourceTypeLayoutIssue[] ScanRepository(string root)
    {
        var sources = Roots.SelectMany(name => ReadSources(root, Path.Combine(root, name), null)).ToArray();
        var issues = new HashSet<SourceTypeLayoutIssue>();
        foreach (var symbols in Configurations)
        {
            var options = CSharpParseOptions.Default
                .WithLanguageVersion(LanguageVersion.Preview)
                .WithPreprocessorSymbols(DefaultSymbols.Concat(symbols));
            foreach (var project in sources.GroupBy(source => source.Project, StringComparer.Ordinal))
            {
                var trees = project.Select(source => CSharpSyntaxTree.ParseText(source.Text, options, source.Path));
                issues.UnionWith(ScanProject(project.Key, trees));
            }
        }

        return issues.OrderBy(issue => issue.BaselineEntry, StringComparer.Ordinal)
            .ThenBy(issue => issue.Position).ToArray();
    }

    public static IEnumerable<SourceTypeLayoutIssue> ScanProject(
        string project,
        IEnumerable<SyntaxTree> trees,
        GeneratorDriverRunResult? generatorRun = null)
    {
        var generated = generatorRun?.GeneratedTrees.ToHashSet(ReferenceEqualityComparer.Instance);
        var partials = new List<SourceTypeLayoutIssue>();
        foreach (var tree in trees)
        {
            if (generated?.Contains(tree) == true)
                continue;

            var errors = tree.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).ToArray();
            if (errors.Length > 0)
                throw new InvalidDataException(string.Join(Environment.NewLine, errors.Select(error => error.ToString())));

            var declarations = tree.GetRoot().DescendantNodes()
                .Where(node => node is BaseTypeDeclarationSyntax or DelegateDeclarationSyntax).ToArray();
            var multipleTopLevelTypes = declarations.Count(node => node.Parent is not TypeDeclarationSyntax) > 1;
            foreach (var node in declarations)
            {
                var symbol = GetSymbolName(node);
                var identifier = node is BaseTypeDeclarationSyntax declaration
                    ? declaration.Identifier
                    : ((DelegateDeclarationSyntax)node).Identifier;
                var line = tree.GetLineSpan(identifier.Span).StartLinePosition.Line + 1;
                if (node.Parent is TypeDeclarationSyntax)
                    yield return new("nested-type", project, tree.FilePath, symbol, identifier.SpanStart, line);
                else if (multipleTopLevelTypes)
                    yield return new("multiple-top-level-types", project, tree.FilePath, symbol, identifier.SpanStart, line);

                if (node is TypeDeclarationSyntax type && type.Modifiers.Any(SyntaxKind.PartialKeyword))
                    partials.Add(new("manual-partial-fragment", project, tree.FilePath, symbol, identifier.SpanStart, line));
            }
        }

        foreach (var group in partials.GroupBy(issue => issue.Symbol, StringComparer.Ordinal))
        {
            if (group.Skip(1).Any())
            {
                foreach (var part in group)
                    yield return part;
            }
        }
    }

    private static string GetSymbolName(SyntaxNode node)
    {
        var namespaceName = string.Join('.', node.Ancestors().OfType<BaseNamespaceDeclarationSyntax>().Reverse()
            .SelectMany(declaration => declaration.Name.DescendantTokens().Where(token => token.IsKind(SyntaxKind.IdentifierToken)))
            .Select(token => token.ValueText));
        var types = node.AncestorsAndSelf().Where(part => part is BaseTypeDeclarationSyntax or DelegateDeclarationSyntax)
            .Reverse().ToArray();
        var typeName = string.Join('+', types.Select(part => part switch
        {
            TypeDeclarationSyntax type => FormatTypeName(type.Identifier, type.Arity),
            EnumDeclarationSyntax type => type.Identifier.ValueText,
            DelegateDeclarationSyntax type => FormatTypeName(type.Identifier, type.Arity),
            _ => throw new InvalidDataException("Declaração de tipo desconhecida."),
        }));

        var qualifiedName = namespaceName.Length == 0 ? typeName : namespaceName + "." + typeName;
        return types[0] is BaseTypeDeclarationSyntax outer && outer.Modifiers.Any(SyntaxKind.FileKeyword)
            ? qualifiedName + " [file:" + node.SyntaxTree.FilePath + "]"
            : qualifiedName;
    }

    private static string FormatTypeName(SyntaxToken identifier, int arity) =>
        arity == 0 ? identifier.ValueText : FormattableString.Invariant($"{identifier.ValueText}`{arity}");

    private static IEnumerable<(string Project, string Path, string Text)> ReadSources(
        string root, string directory, string? inheritedProject)
    {
        var projectFile = Directory.EnumerateFiles(directory, "*.csproj").SingleOrDefault();
        var project = projectFile is null ? inheritedProject : RepositoryPath(root, projectFile);
        foreach (var file in Directory.EnumerateFiles(directory, "*.cs"))
            yield return (project ?? RepositoryPath(root, directory), RepositoryPath(root, file), File.ReadAllText(file));

        foreach (var child in Directory.EnumerateDirectories(directory))
        {
            if (!ArtifactDirectories.Contains(Path.GetFileName(child))
                && !File.GetAttributes(child).HasFlag(FileAttributes.ReparsePoint))
            {
                foreach (var source in ReadSources(root, child, project))
                    yield return source;
            }
        }
    }

    private static string RepositoryPath(string root, string path) =>
        Path.GetRelativePath(root, path).Replace(Path.DirectorySeparatorChar, '/');
}
