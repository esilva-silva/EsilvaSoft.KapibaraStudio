namespace EsilvaSoft.KapibaraStudio.Infrastructure;

/// <summary>
/// Additive field (absent in older rows = <see cref="ExternalClient"/>): a per-session channel of an integrated
/// provider (ADR-056) is never accepted as an external MCP client and is revoked as an orphan when no session owns it.
/// </summary>
internal enum AgentChannelPurpose { ExternalClient = 0, Session = 1 }
