using System.ComponentModel;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.ClaudeCode;

/// <summary>Pasta de workspace já capturada para uma sessão; ausente (null) em consultas de estado.</summary>
internal sealed record WorkspaceRequest(string? Directory);
