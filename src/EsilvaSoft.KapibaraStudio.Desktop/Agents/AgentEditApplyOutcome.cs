using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Editing;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Desktop.Agents;


/// <summary>Outcome of an apply/revert of a whole proposal.</summary>
public sealed record AgentEditApplyOutcome(bool Succeeded, IReadOnlyList<AgentEditHunkState> States, int Changed, int Stale, string? ErrorCode = null);
