using System.Runtime.CompilerServices;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using MongoDB.Driver;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

// Expiration/revocation are lab lifetime events of a real production turn scope, not persisted user grants.
internal sealed class FixtureTurnScopes : IAgentNativeChatTurnScopes
{
    private readonly AgentNativeChatTurnScopeRegistry _inner = new();
    internal string Scenario { get; set; } = "success";
    public bool Register(AgentNativeChatTurnScope scope) => _inner.Register(scope);
    public AgentNativeChatTurnScope? Find(Guid sessionId, Guid turnId)
    {
        if (Scenario is "grant_expired" or "grant_revoked") _inner.Remove(sessionId, turnId);
        return _inner.Find(sessionId, turnId);
    }
    public IReadOnlyList<AgentNativeChatTurnScope> Snapshot() => _inner.Snapshot();
    public bool Remove(Guid sessionId, Guid turnId) => _inner.Remove(sessionId, turnId);
}
