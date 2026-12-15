using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

internal sealed record AgentRuntimeTurnFailure(string Code, LocalToolCallRejection? ToolCallRejection);
