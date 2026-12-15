using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Testing;

/// <summary>Test doubles for lote 10 write tests. None of them simulates MongoDB integrity; see the real-Mongo suite.</summary>
internal static class AgentWriteTestDoubles
{
    public static readonly Guid PrincipalId = Guid.Parse("7a1f0c3e-5a55-4c0b-9df4-7cb1e3a8e0a1");
    public static readonly Guid OtherPrincipalId = Guid.Parse("7a1f0c3e-5a55-4c0b-9df4-7cb1e3a8e0a2");
    public static readonly Guid SessionId = Guid.Parse("7a1f0c3e-2b35-4e47-8f71-08a1a7e2a1b1");
    public static readonly Guid TurnId = Guid.Parse("7a1f0c3e-2b35-4e47-8f71-08a1a7e2a1b2");
    public const string StateHash = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";

    public static AgentWriteProposal Proposal(
        Guid? approvalId = null, Guid? principalId = null, Guid? sessionId = null, Guid? turnId = null,
        Guid? invocationId = null, string payload = "{\"$set\":{\"v\":2}}",
        AgentPrincipalOrigin origin = AgentPrincipalOrigin.Internal, Guid? generation = null) =>
        new(AgentWriteOperationKind.UpdateOne, AgentToolRegistry.UpdateOneToolName, 1, AgentToolRisk.Write,
            AgentPermission.UpdateDocuments, principalId ?? PrincipalId, origin, sessionId ?? SessionId,
            turnId ?? TurnId, invocationId ?? Guid.Parse("7a1f0c3e-0000-4e47-8f71-08a1a7e2a1b3"),
            approvalId ?? Guid.Parse("7a1f0c3e-0000-4e47-8f71-08a1a7e2a1b4"), null,
            Guid.Parse("7a1f0c3e-0000-4e47-8f71-08a1a7e2a1b5"),
            generation ?? Guid.Parse("7a1f0c3e-0000-4e47-8f71-08a1a7e2a1b6"), 3, "Local", "app", "items", "1",
            payload, null, false, false, 5_000, StateHash, "{\"_id\":1,\"v\":1}");
}
