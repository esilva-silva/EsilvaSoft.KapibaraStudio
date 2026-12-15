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
internal sealed record CaseResult(string Id, string Tool, JsonElement Arguments, string Scenario, string Status,
    string? ErrorCode, string? ToolResponse, bool OutputSchemaValidated, object[] Audit, int ProposalCount, bool Matches,
    string? RuntimeErrorCode, string[] PriorToolResponses, int MaxResultBytes, FixtureMongoCommand[] MongoCommands);
