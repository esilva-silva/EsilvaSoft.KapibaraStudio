using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Application;

internal static class ProfilerRecoveryPolicy
{
    internal static bool RequiresRestore(ProfilerCaptureTicket ticket, ProfilerSettings observed)
    {
        // The command may have succeeded before the local ticket could be closed.
        if (observed == ticket.Previous) return false;
        if (observed == ticket.Applied) return true;
        throw new InvalidOperationException("A configuração foi alterada por outro ator; restauração recusada.");
    }

    internal static void EnsureRestored(ProfilerSettings previous, ProfilerConfigurationResult result)
    {
        if (result.Level != previous.Level || result.SlowMs != previous.SlowMs
            || result.SampleRate != previous.SampleRate || result.FilterConfigured)
            throw new InvalidOperationException("A restauração foi enviada, mas a releitura não confirmou o estado anterior.");
    }
}
