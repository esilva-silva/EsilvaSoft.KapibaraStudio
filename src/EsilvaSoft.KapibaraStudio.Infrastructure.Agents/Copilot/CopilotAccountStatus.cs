using EsilvaSoft.KapibaraStudio.SystemAdapters.Copilot;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.SystemAdapters;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using GitHub.Copilot;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Copilot;


/// <summary>Somente classificação fixa; nunca inclui usuário, token ou mensagem nativa.</summary>
public sealed record CopilotAccountStatus(CopilotAccountState State, CopilotCliAvailability? CliAvailability = null);
