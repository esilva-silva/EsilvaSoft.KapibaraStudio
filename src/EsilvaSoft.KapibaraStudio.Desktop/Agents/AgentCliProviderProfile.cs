namespace EsilvaSoft.KapibaraStudio.Desktop.Agents;

/// <summary>
/// Static, I/O-free description supplied by the composition root: names shown in explanatory text ("sign in through
/// {CliName}", "sent to {RecipientName}"), the exact sign-in command for manual use and the fixed locations the CLI
/// itself uses for transcripts and its own credential (shown as notices; the app never opens them).
/// </summary>
public sealed record AgentCliProviderProfile(
    string CliName,
    string RecipientName,
    string SignInCommand,
    string TranscriptLocation,
    string CredentialLocation,
    string? ConfigLocation = null,
    bool UsesBrowserAppServerLogin = false,
    string SignOutMessageKey = "agentCliSignOutMessage",
    string CredentialNoticeKey = "agentCliNoticeCredential",
    string? SubscriptionReadyMessageKey = null,
    string? SignInCompletedMessageKey = null);
