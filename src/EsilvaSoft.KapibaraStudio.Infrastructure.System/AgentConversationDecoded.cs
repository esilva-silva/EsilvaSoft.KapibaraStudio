using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using LiteDB;
using JsonSerializer = System.Text.Json.JsonSerializer;

namespace EsilvaSoft.KapibaraStudio.Infrastructure;


/// <summary>
/// Classification of one stored conversation. Metadata fields are best effort (null when unreadable) and come from
/// the top-level fields, so a listing can still name an unreadable or newer-format document.
/// </summary>
internal sealed record AgentConversationDecoded(
    AgentStoredDocumentState State,
    Guid Id,
    AgentConversation? Conversation,
    string? ProviderId,
    string? Title,
    DateTimeOffset? UpdatedAt,
    long Revision);
