using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.FakeClaudeCode;

/// <summary>Eventos imutáveis do cenário, em ordem de publicação por todos os processos do CLI falso.</summary>
internal static class FakeClaudeLog
{
    private const string EventPattern = "fake-claude.log.*.json";

    public static void Publish(string directory, byte[] json) => WithLock(directory, () =>
    {
        // Só o descarte da fixture remove eventos. Um processo morto antes do Move deixa apenas o pendente.
        var sequence = Directory.GetFiles(directory, EventPattern).Length + 1;
        var pending = Path.Combine(directory, "fake-claude.log.pending");
        File.WriteAllBytes(pending, json);
        File.Move(pending, Path.Combine(directory, FormattableString.Invariant($"fake-claude.log.{sequence:D10}.json")));
    });

    public static JsonElement[] Read(string directory)
    {
        string[] paths = [];
        WithLock(directory, () => paths = Directory.GetFiles(directory, EventPattern));
        Array.Sort(paths, StringComparer.Ordinal);
        return [.. paths.Select(static path => JsonElement.Parse(File.ReadAllBytes(path)))];
    }

    private static void WithLock(string directory, Action action)
    {
        var path = Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory));
        var key = SHA256.HashData(Encoding.UTF8.GetBytes(OperatingSystem.IsWindows() ? path.ToUpperInvariant() : path));
        // No Linux o adaptador inicia cada CLI via setsid, em sessão distinta da fixture.
        using var gate = new Mutex("FakeClaudeLog." + Convert.ToHexString(key),
            new NamedWaitHandleOptions { CurrentUserOnly = true, CurrentSessionOnly = false });
        try
        {
            if (!gate.WaitOne(TimeSpan.FromSeconds(10)))
            {
                throw new TimeoutException("Tempo esgotado ao acessar o log do CLI falso.");
            }
        }
        catch (AbandonedMutexException)
        {
            // O processo anterior foi encerrado. A thread atual já adquiriu o mutex.
        }

        try
        {
            action();
        }
        finally
        {
            gate.ReleaseMutex();
        }
    }
}
