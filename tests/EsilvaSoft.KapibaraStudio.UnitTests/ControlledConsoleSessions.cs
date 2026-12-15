using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class ControlledConsoleSessions(TimeSpan deadline) : IConsoleDatabaseSessionFactory
{
    private int _next;
    public ControlledConsoleSession First { get; } = new(deadline);
    public ControlledConsoleSession Second { get; } = new(deadline);

    public IConsoleDatabaseSession Create(IReadOnlyList<ConnectionProfile> resolvedProfiles, int documentLimit, int timeoutMs) =>
        Interlocked.Increment(ref _next) switch
        {
            1 => First,
            2 => Second,
            _ => throw new InvalidOperationException("Sessão de Console não esperada.")
        };

}
