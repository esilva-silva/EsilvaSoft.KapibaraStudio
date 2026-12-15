namespace EsilvaSoft.KapibaraStudio.SystemAdapters.Copilot;

internal static class CopilotPersistentSessionPaths
{
    internal static string Normalize(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (path.Length > CopilotVolatileSessionFsStore.MaxPathLength || path.Contains('\0') || path.Any(char.IsControl))
            throw new IOException("Caminho SessionFs inválido.");
        var parts = path.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Any(static part => part is "." or ".." || part.Contains(':') || part.StartsWith("//", StringComparison.Ordinal)))
            throw new IOException("Caminho SessionFs fora da raiz virtual.");
        return parts.Length == 0 ? "/" : "/" + string.Join('/', parts);
    }

    internal static void EnsureNotReparsePoint(string path)
    {
        if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
            throw new IOException("SessionFs não aceita links simbólicos ou reparse points.");
    }

    internal static IEnumerable<string> EnumerateSafeTree(string root)
    {
        var pending = new Stack<string>();
        pending.Push(root);
        while (pending.TryPop(out var directory))
        {
            foreach (var entry in Directory.EnumerateFileSystemEntries(directory))
            {
                EnsureNotReparsePoint(entry);
                yield return entry;
                if (Directory.Exists(entry)) pending.Push(entry);
            }
        }
    }
}
