using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>
/// Unitary, literal Mongo writes used only after agent authorization, an operation-bound approval and a durable
/// audit intent. Implementations never upsert, never touch more than one document, never retry after the command
/// may have reached the server, and never resolve ENV/JavaScript in inputs.
/// </summary>
/// <remarks>
/// Contract revision 2 (lote 10, P7-L10-REG), rules every implementation must enforce before sending anything:
/// <list type="bullet">
/// <item>Every mutating request carries <see cref="AgentMongoWriteApproval"/>, which only the registry can create after
/// atomically consuming the single-use human approval. The type has no public constructor and exists only after consumption; a missing approval is <see cref="AgentMongoWriteStatus.InvalidRequest"/>, nothing sent.</item>
/// <item>Every request carries the approved <c>SourceGenerationId</c>; a profile whose generation differs is <see cref="AgentMongoWriteStatus.NotSent"/>.</item>
/// <item><c>MaxTimeMs</c> is 1..30000 and is applied to the server command; out of range is <see cref="AgentMongoWriteStatus.InvalidRequest"/>.</item>
/// <item>Insert: the document always contains the <c>_id</c> fixed by the registry before approval, so an uncertain
/// outcome can be reconciled by that exact id; a duplicate key is <see cref="AgentMongoWriteStatus.Conflict"/>.</item>
/// <item>Update/delete: the filter is the complete approved pre-image (<c>ExpectedStateEjson</c>, whose canonical hash
/// must equal <c>ExpectedStateHash</c>), so the precondition is atomic in one command. After a non-matching command,
/// the source may report <see cref="AgentMongoWriteStatus.NotFound"/> (no document with that <c>_id</c>) or
/// <see cref="AgentMongoWriteStatus.Conflict"/> (document changed); never a second write attempt.</item>
/// <item>Drop index: MongoDB offers no atomic compare-and-drop. Without a real atomic precondition the source returns
/// <see cref="AgentMongoWriteStatus.PreconditionUnavailable"/> without sending the drop; never simulate it with a
/// read followed by a drop. <c>_id_</c> and <c>*</c> are always <see cref="AgentMongoWriteStatus.InvalidRequest"/>.</item>
/// <item>Create index: an existing index with the identical canonical specification is <see cref="AgentMongoWriteStatus.Applied"/>
/// with <c>AffectedCount</c> 0 (idempotent, nothing created); the same name or keys with a different specification is
/// <see cref="AgentMongoWriteStatus.Conflict"/>.</item>
/// </list>
/// </remarks>
public interface IAgentMongoWriteSource
{
    /// <summary>Reads the current target so the approval can show and bind the exact before-state. Never writes.</summary>
    Task<AgentMongoWriteSnapshot> ReadTargetAsync(ConnectionProfile profile, AgentMongoWriteTarget target,
        CancellationToken cancellationToken);

    Task<AgentMongoWriteResult> InsertOneAsync(ConnectionProfile profile, AgentMongoInsertRequest request,
        CancellationToken cancellationToken);

    /// <summary>Update-operator document applied to exactly one <c>_id</c>, atomically conditioned on the approved pre-image.</summary>
    Task<AgentMongoWriteResult> UpdateOneAsync(ConnectionProfile profile, AgentMongoUpdateRequest request,
        CancellationToken cancellationToken);

    Task<AgentMongoWriteResult> DeleteOneAsync(ConnectionProfile profile, AgentMongoDeleteRequest request,
        CancellationToken cancellationToken);

    Task<AgentMongoWriteResult> CreateIndexAsync(ConnectionProfile profile, AgentMongoCreateIndexRequest request,
        CancellationToken cancellationToken);

    /// <summary>Never drops <c>_id_</c>; without an atomic definition precondition returns PreconditionUnavailable unsent.</summary>
    Task<AgentMongoWriteResult> DropIndexAsync(ConnectionProfile profile, AgentMongoDropIndexRequest request,
        CancellationToken cancellationToken);
}
