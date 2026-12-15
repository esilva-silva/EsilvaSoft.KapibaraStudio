namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>
/// I/O-free policy for account checks. Unknown providers and runtimes that cannot guarantee a non-interactive check
/// must reject automatic checks. Network access, when declared, is restricted to official account/model discovery;
/// it does not permit inference, login or forwarding application context.
/// </summary>
public sealed record AgentAccountCheckPolicy(
    bool SupportsAutomaticCheck,
    bool MayUseNetwork,
    bool MayShowCredentialDialog = false)
{
    public static AgentAccountCheckPolicy Unsupported { get; } = new(false, false);

    public bool AllowsAutomaticCheck => SupportsAutomaticCheck && !MayShowCredentialDialog;
}
