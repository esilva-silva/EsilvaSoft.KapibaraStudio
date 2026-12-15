using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class CapturingConsoleSessionFactory(TimeSpan deadline) : IConsoleDatabaseSessionFactory
{
    public ControlledConsoleSession Session { get; } = new(deadline);
    public Func<string, string>? Localize { get; private set; }
    public (IReadOnlyList<ConnectionProfile> Profiles, int DocumentLimit, int TimeoutMs)? Creation { get; private set; }

    public void SetLocalization(Func<string, string> localize) => Localize = localize;

    public IConsoleDatabaseSession Create(IReadOnlyList<ConnectionProfile> resolvedProfiles, int documentLimit, int timeoutMs)
    {
        if (Creation is not null) throw new InvalidOperationException("Esperava-se uma única sessão para esta execução.");
        Creation = (resolvedProfiles.ToArray(), documentLimit, timeoutMs);
        return Session;
    }
}
