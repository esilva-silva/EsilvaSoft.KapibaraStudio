using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal delegate IAsyncEnumerable<AgentProviderEvent> RuntimeStreamTestTurnScript(
    RuntimeStreamTestScriptedSession session, AgentTurnRequest request, CancellationToken cancellationToken);
