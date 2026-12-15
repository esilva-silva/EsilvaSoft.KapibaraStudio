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

internal sealed record AgentFixtureCase(string Id, string Tool, JsonElement Arguments, string Database, string Collection,
    string Scenario, string ExpectedStatus, string? ExpectedErrorCode, string? ExpectedToolResponse = null,
    string[]? VolatileFields = null, string? ExpectedAuditReason = null);
