using System.Text.Json.Serialization;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;


/// <summary>Atlas index metadata only; no collection documents or arbitrary aggregate input.</summary>
public sealed record AgentMongoSearchIndexSummary(string Name, string Type, string Status, bool Queryable,
    IReadOnlyList<string> FieldPaths);
