using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using LiteDB;
using JsonSerializer = System.Text.Json.JsonSerializer;

namespace EsilvaSoft.KapibaraStudio.Infrastructure;

/// <summary>Result of reading one stored permission document.</summary>
internal sealed record AgentProviderPermissionsDecoded(AgentStoredDocumentState State, AgentProviderPermissions? Permissions);
