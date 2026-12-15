using LiteDB;

namespace EsilvaSoft.KapibaraStudio.Infrastructure;

internal sealed class AgentChannelDocument
{
    [BsonId] public Guid Id { get; init; }
    public int SchemaVersion { get; init; } = LiteDbAgentPrincipals.AgentChannelSchemaVersion;
    public Guid PrincipalId { get; init; }
    public int Origin { get; init; }
    public int State { get; set; }
    public Guid? ProofReferenceId { get; init; }
    public int ProofReferenceVersion { get; init; }
    public bool ProofCleanupPending { get; set; }
    public int Purpose { get; init; }
    public long CreatedAtUtcTicks { get; init; }
}
