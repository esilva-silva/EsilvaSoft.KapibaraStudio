using EsilvaSoft.KapibaraStudio.Application.Agents;
namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.ClaudeCode;


/// <summary>
/// Escolha do cwd do turno (ADR-054 revisada): a pasta de workspace do usuário quando ela é segura; senão a pasta
/// dedicada vazia do app. Nunca o diretório de dados, o LiteDB, <c>~/.claude</c>, <c>~/.ssh</c>, o perfil inteiro ou
/// a raiz de um volume — nem uma pasta que contenha algum deles.
/// </summary>
internal static class ClaudeCodeWorkspacePolicy
{
    private static StringComparison Comparison =>
        OperatingSystem.IsWindows() || OperatingSystem.IsMacOS() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    /// <summary>
    /// Mesma decisão de <see cref="Resolve"/>, sem criar a pasta dedicada nem lançar: usada pela UI para mostrar, antes
    /// de abrir a sessão, qual pasta a CLI poderá ler e por que uma candidata foi recusada.
    /// </summary>
    public static ClaudeCodeWorkingDirectoryPreview Preview(ClaudeCodeAgentProviderOptions options, string homeDirectory, string? requested, IClaudeCodeSystem system)
    {
        var home = Normalize(homeDirectory);
        var areas = ProtectedAreas(options, home, system);
        var evaluation = Evaluate(requested, home, areas, system);
        if (evaluation.Rejection == ClaudeCodeWorkspaceRejection.None)
        {
            return new(evaluation.Directory!, ClaudeCodeWorkingDirectoryKind.Workspace, ClaudeCodeWorkspaceRejection.None);
        }

        var dedicated = Normalize(options.ResolveDedicatedWorkingDirectory(system));
        var dedicatedUsable = Check(dedicated, home, areas).Rejection == ClaudeCodeWorkspaceRejection.None;
        return new(dedicated, ClaudeCodeWorkingDirectoryKind.Dedicated, evaluation.Rejection, evaluation.Area, evaluation.Relation,
            dedicatedUsable);
    }

    /// <summary>
    /// Resolve o cwd de uma sessão a partir da pasta de workspace já capturada pelo chamador (<paramref name="requested"/>;
    /// esta classe nunca lê estado de UI). Cria a pasta dedicada só quando <paramref name="createDedicated"/> é verdadeiro
    /// (criação de sessão); consultas de estado usam <see cref="ProbeWorkingDirectory"/> e não criam nada.
    /// </summary>
    public static (string Directory, ClaudeCodeWorkingDirectoryKind Kind) Resolve(
        ClaudeCodeAgentProviderOptions options, string homeDirectory, string? requested, bool createDedicated, IClaudeCodeSystem system)
    {
        var preview = Preview(options, homeDirectory, requested, system);
        if (preview.Kind == ClaudeCodeWorkingDirectoryKind.Workspace)
        {
            return (preview.Directory, preview.Kind);
        }

        if (!preview.DedicatedDirectoryUsable)
        {
            throw new InvalidOperationException("A pasta dedicada do Claude Code não pode ficar em área protegida.");
        }

        if (createDedicated)
        {
            system.CreateDirectory(preview.Directory);
        }

        return (preview.Directory, preview.Kind);
    }

    /// <summary>
    /// cwd de consultas curtas (<c>--version</c>, <c>auth status</c>, login/logout): a pasta dedicada se já existir, senão
    /// a pasta temporária do usuário. Não cria diretórios nem lê a pasta de workspace. Com <c>--setting-sources user</c>
    /// o cwd não altera a autenticação observada (spike: fontes de projeto excluídas).
    /// </summary>
    public static string ProbeWorkingDirectory(ClaudeCodeAgentProviderOptions options, IClaudeCodeSystem system)
    {
        try
        {
            var dedicated = Normalize(options.ResolveDedicatedWorkingDirectory(system));
            if (system.DirectoryExists(dedicated))
            {
                return dedicated;
            }
        }
        catch (Exception exception) when (exception is ArgumentException or IOException or NotSupportedException)
        {
        }

        return Normalize(system.TemporaryDirectory);
    }

    /// <summary>Compatibilidade de testes: áreas na ordem dados, LiteDB, <c>.claude</c>, <c>.ssh</c>.</summary>
    internal static string? TryAcceptWorkspace(string? requested, string home, IReadOnlyList<string> protectedPaths, IClaudeCodeSystem system)
    {
        ClaudeCodeProtectedArea[] order = [ClaudeCodeProtectedArea.AppData, ClaudeCodeProtectedArea.Database,
            ClaudeCodeProtectedArea.ClaudeConfig, ClaudeCodeProtectedArea.SshKeys];
        var areas = protectedPaths.Select((path, index) => (path, index < order.Length ? order[index] : ClaudeCodeProtectedArea.AppData)).ToArray();
        var evaluation = Evaluate(requested, Normalize(home), areas, system);
        return evaluation.Rejection == ClaudeCodeWorkspaceRejection.None ? evaluation.Directory : null;
    }

    private static (string Path, ClaudeCodeProtectedArea Area)[] ProtectedAreas(ClaudeCodeAgentProviderOptions options, string home, IClaudeCodeSystem system) =>
    [
        (Normalize(options.ResolveAppDataDirectory(system)), ClaudeCodeProtectedArea.AppData),
        (Normalize(options.ResolveDatabasePath(system)), ClaudeCodeProtectedArea.Database),
        (Path.Combine(home, ".claude"), ClaudeCodeProtectedArea.ClaudeConfig),
        (Path.Combine(home, ".ssh"), ClaudeCodeProtectedArea.SshKeys),
    ];

    private static Evaluation Evaluate(string? requested, string home, IReadOnlyList<(string Path, ClaudeCodeProtectedArea Area)> areas, IClaudeCodeSystem system)
    {
        if (requested is null || string.IsNullOrWhiteSpace(requested))
        {
            return new(null, ClaudeCodeWorkspaceRejection.NotProvided);
        }

        if (!Path.IsPathFullyQualified(requested) || requested.Any(char.IsControl))
        {
            return new(null, ClaudeCodeWorkspaceRejection.InvalidPath);
        }

        string full;
        try
        {
            full = Normalize(requested);
            if (PathEquals(full, Path.GetPathRoot(full) ?? string.Empty))
            {
                // Antes de resolver links: a raiz de um volume não é um link e a consulta pode falhar por permissão.
                return new(null, ClaudeCodeWorkspaceRejection.VolumeRoot);
            }

            if (!system.DirectoryExists(full))
            {
                return new(null, ClaudeCodeWorkspaceRejection.NotFound);
            }

            // Um link simbólico é avaliado pelo destino final: o apelido não contorna as áreas protegidas.
            full = Normalize(system.ResolveDirectoryLink(full));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return new(null, ClaudeCodeWorkspaceRejection.Unreadable);
        }

        return Check(full, home, areas);
    }

    private static Evaluation Check(string full, string home, IReadOnlyList<(string Path, ClaudeCodeProtectedArea Area)> areas)
    {
        if (PathEquals(full, Path.GetPathRoot(full) ?? string.Empty))
        {
            return new(null, ClaudeCodeWorkspaceRejection.VolumeRoot);
        }

        if (PathEquals(full, home))
        {
            return new(null, ClaudeCodeWorkspaceRejection.UserProfile);
        }

        foreach (var (path, area) in areas)
        {
            if (IsSameOrInside(full, path))
            {
                return new(null, ClaudeCodeWorkspaceRejection.ProtectedArea, area, ClaudeCodeProtectedRelation.SameOrInside);
            }

            if (IsSameOrInside(path, full))
            {
                return new(null, ClaudeCodeWorkspaceRejection.ProtectedArea, area, ClaudeCodeProtectedRelation.Contains);
            }
        }

        return new(full, ClaudeCodeWorkspaceRejection.None);
    }

    internal static string Normalize(string path) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));

    internal static bool PathEquals(string left, string right) =>
        string.Equals(Path.TrimEndingDirectorySeparator(left), Path.TrimEndingDirectorySeparator(right), Comparison);

    /// <summary>True quando <paramref name="path"/> é <paramref name="container"/> ou está dentro dele.</summary>
    internal static bool IsSameOrInside(string path, string container)
    {
        var normalizedPath = Path.TrimEndingDirectorySeparator(path);
        var normalizedContainer = Path.TrimEndingDirectorySeparator(container);
        if (PathEquals(normalizedPath, normalizedContainer))
        {
            return true;
        }

        var prefix = normalizedContainer.EndsWith(Path.DirectorySeparatorChar) ? normalizedContainer : normalizedContainer + Path.DirectorySeparatorChar;
        return normalizedPath.StartsWith(prefix, Comparison);
    }
}
