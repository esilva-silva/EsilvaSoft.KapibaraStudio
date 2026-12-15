using System.Collections.Concurrent;
using System.Text.Json;
using System.Threading.Channels;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;


namespace EsilvaSoft.KapibaraStudio.Testing;

internal delegate IAsyncEnumerable<AgentProviderEvent> AgentRuntimeWriteScript(
    AgentRuntimeWriteScriptSession session, AgentTurnRequest request, CancellationToken cancellationToken);
