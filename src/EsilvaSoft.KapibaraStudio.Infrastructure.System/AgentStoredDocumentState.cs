using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using LiteDB;
using JsonSerializer = System.Text.Json.JsonSerializer;

namespace EsilvaSoft.KapibaraStudio.Infrastructure;

/// <summary>How a stored agent document was classified when read.</summary>
internal enum AgentStoredDocumentState
{
    Readable = 0,
    Unreadable = 1,
    UnsupportedVersion = 2,
}
