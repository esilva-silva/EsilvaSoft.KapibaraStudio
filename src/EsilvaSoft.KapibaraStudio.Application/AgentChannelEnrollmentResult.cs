using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Application;

/// <summary>
/// The channel proof lives only in the operating-system store under <see cref="ProofReference"/>; the trusted
/// launcher of the channel (for example the MCP proxy running as the same OS user) reads it from there. The
/// proof is never returned, persisted in LiteDB, written to configuration files or passed on a command line.
/// </summary>
/// <remarks><see cref="PrincipalId"/> is the opaque grant subject used to configure the channel's policy.</remarks>
public sealed record AgentChannelEnrollmentResult(
    AgentChannelEnrollmentStatus Status,
    Guid? ChannelId = null,
    Guid? PrincipalId = null,
    SecretReference? ProofReference = null,
    SecretStoreFailureCode? FailureCode = null);
