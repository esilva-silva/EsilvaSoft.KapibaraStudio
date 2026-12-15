using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed record AgentToolRegistryGateTestCopilotReadScenario(ConnectionProfile Profile, AgentOutputDestination Destination,
    AgentInvocationContext Context, AgentToolRegistry Registry, CountingFind Find, CountingDistinct Distinct,
    CountingExplain Explain, MemoryAudit Audit,
    RecordingConfirmation? Confirmation);
