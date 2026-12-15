using System.ComponentModel;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.ClaudeCode;

internal sealed record Availability(
    ClaudeCodeUnavailableReason Reason,
    ClaudeCodeLaunchProfile? Profile = null);
