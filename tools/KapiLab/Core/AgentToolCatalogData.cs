using EsilvaSoft.KapibaraStudio.Application.Agents;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

public sealed record AgentToolCatalogData(string Schema, string ProviderId, string Surface, string Scope, bool Complete, AgentToolCatalogTool[] Tools,
    string? Mode = null, string ApproveOmissionReason = "approve pertence à confirmação do turno; não é uma tool do modelo local.",
    string DescriptionVersion = AgentToolDescriptions.Version);
