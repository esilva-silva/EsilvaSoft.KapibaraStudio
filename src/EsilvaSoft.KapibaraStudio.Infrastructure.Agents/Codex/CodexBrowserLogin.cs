using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.CodexAppServer;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Codex;


/// <summary>The validated browser destination is returned only to the UI action that opens it.</summary>
internal sealed record CodexBrowserLogin(Guid LoginId, Uri AuthorizationUrl);
