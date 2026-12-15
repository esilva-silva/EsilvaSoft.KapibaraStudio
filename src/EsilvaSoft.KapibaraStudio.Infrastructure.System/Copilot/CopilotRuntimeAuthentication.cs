using GitHub.Copilot;
using GitHub.Copilot.Rpc;

namespace EsilvaSoft.KapibaraStudio.SystemAdapters.Copilot;

// SDK-specific ports stay inside the adapter boundary; SDK DTOs never enter Application/Core.
internal sealed record CopilotRuntimeAuthentication(bool IsAuthenticated, string? AuthType);
